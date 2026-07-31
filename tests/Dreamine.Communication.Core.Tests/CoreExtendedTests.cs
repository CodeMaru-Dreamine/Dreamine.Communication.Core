using System.Text;
using Dreamine.Communication.Abstractions.Enums;
using Dreamine.Communication.Abstractions.Models;
using Dreamine.Communication.Abstractions.Options;
using Dreamine.Communication.Core.Buses;
using Dreamine.Communication.Core.Framing;
using Dreamine.Communication.Core.Protocols;
using Dreamine.Communication.Core.Queues;
using Dreamine.Communication.Core.Routing;
using Xunit;

namespace Dreamine.Communication.Core.Tests;

public sealed class CoreExtendedTests
{
    [Fact]
    public async Task Delimiter_codec_preserves_multiple_buffered_frames()
    {
        var codec = new DelimiterMessageFrameCodec("|", Encoding.UTF8, 16);
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("one|two|"));

        Assert.Equal("one", Encoding.UTF8.GetString((await codec.ReadFrameAsync(stream))!));
        Assert.Equal("two", Encoding.UTF8.GetString((await codec.ReadFrameAsync(stream))!));
        Assert.Null(await codec.ReadFrameAsync(stream));

        await using var output = new MemoryStream();
        await codec.WriteFrameAsync(output, Encoding.UTF8.GetBytes("ok"));
        Assert.Equal("ok|", Encoding.UTF8.GetString(output.ToArray()));
    }

    [Fact]
    public async Task Delimiter_codec_returns_partial_frame_and_rejects_oversize()
    {
        var codec = new DelimiterMessageFrameCodec("|", Encoding.UTF8, 3);
        await using var partial = new MemoryStream(Encoding.UTF8.GetBytes("abc"));
        await using var oversized = new MemoryStream(Encoding.UTF8.GetBytes("abcd|"));

        Assert.Equal("abc", Encoding.UTF8.GetString((await codec.ReadFrameAsync(partial))!));
        await Assert.ThrowsAsync<InvalidDataException>(() => codec.ReadFrameAsync(oversized));
        Assert.Throws<ArgumentException>(() => new DelimiterMessageFrameCodec("", Encoding.UTF8, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DelimiterMessageFrameCodec("|", Encoding.UTF8, 0));
    }

    [Fact]
    public async Task Raw_codec_round_trips_available_bytes()
    {
        var codec = new RawAvailableMessageFrameCodec(4);
        await using var stream = new MemoryStream();

        await codec.WriteFrameAsync(stream, [1, 2, 3]);
        stream.Position = 0;

        Assert.Equal([1, 2, 3], await codec.ReadFrameAsync(stream));
        Assert.Null(await codec.ReadFrameAsync(stream));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RawAvailableMessageFrameCodec(0));
    }

    [Fact]
    public async Task Queue_orders_requeues_drops_and_clears_messages()
    {
        var queue = new InMemoryOutboundMessageQueue(new OutboundQueueOptions
        {
            MaxQueueSize = 2,
            DropOldestWhenFull = true,
        });
        var one = Queued("one");
        var two = Queued("two");
        var three = Queued("three");

        await queue.EnqueueAsync(one);
        await queue.EnqueueAsync(two);
        await queue.EnqueueAsync(three);
        Assert.Same(two, await queue.TryDequeueAsync());
        await queue.EnqueueFrontAsync(one);
        Assert.Same(one, await queue.TryDequeueAsync());
        Assert.Same(three, await queue.TryDequeueAsync());
        Assert.Null(await queue.TryDequeueAsync());

        await queue.EnqueueAsync(one);
        queue.Clear();
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public async Task Queue_rejects_invalid_capacity_and_full_queue()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new InMemoryOutboundMessageQueue(new OutboundQueueOptions { MaxQueueSize = 0 }));
        var queue = new InMemoryOutboundMessageQueue(new OutboundQueueOptions
        {
            MaxQueueSize = 1,
            DropOldestWhenFull = false,
        });
        await queue.EnqueueAsync(Queued("one"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => queue.EnqueueAsync(Queued("two")).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => queue.EnqueueFrontAsync(Queued("two")).AsTask());
    }

    [Fact]
    public void Queued_message_tracks_expiration_and_failure()
    {
        var now = DateTimeOffset.UtcNow;
        var queued = new QueuedOutboundMessage(Envelope("route"), now, 2, "old");
        var failed = queued.WithFailure(new InvalidOperationException("boom"));

        Assert.False(queued.IsExpired(null, now.AddDays(1)));
        Assert.True(queued.IsExpired(TimeSpan.FromSeconds(1), now.AddSeconds(2)));
        Assert.Equal(3, failed.AttemptCount);
        Assert.Equal("boom", failed.LastError);
        Assert.Same(queued.Message, failed.Message);
    }

    [Fact]
    public async Task Router_registers_routes_invokes_snapshot_and_unregisters()
    {
        var router = new MessageRouter();
        var calls = 0;
        Task Handler(MessageEnvelope _, CancellationToken __) { calls++; return Task.CompletedTask; }

        router.Register("route", Handler);
        await router.RouteAsync(Envelope("route"));
        await router.RouteAsync(Envelope("missing"));
        Assert.Equal(1, calls);
        Assert.True(router.Unregister("route", Handler));
        Assert.False(router.Unregister("route", Handler));
        router.Clear();
    }

    [Fact]
    public async Task In_memory_bus_requires_connection_and_publishes()
    {
        await using var bus = new InMemoryMessageBus();
        var received = new List<MessageEnvelope>();
        var message = Envelope("route");

        Assert.Equal(TransportKind.InMemory, bus.Kind);
        await Assert.ThrowsAsync<InvalidOperationException>(() => bus.PublishAsync(message));
        await bus.SubscribeAsync("route", (item, _) => { received.Add(item); return Task.CompletedTask; });
        await bus.ConnectAsync();
        await bus.PublishAsync(message);
        await bus.PublishAsync(Envelope("missing"));
        Assert.Same(message, Assert.Single(received));
        await bus.DisconnectAsync();
        Assert.Equal(ConnectionState.Disconnected, bus.State);
    }

    [Fact]
    public void Raw_json_adapter_extracts_metadata_and_encodes_payload()
    {
        var adapter = new RawJsonProtocolAdapter(Encoding.Unicode, "fallback", "Fallback");
        var decoded = adapter.Decode(Encoding.Unicode.GetBytes("""{"topic":"sensor","name":"Reading","value":7}"""));

        Assert.Equal("sensor", decoded.Route);
        Assert.Equal("Reading", decoded.Name);
        Assert.Equal("application/json", decoded.Headers["ContentType"]);
        Assert.Contains("\"value\":7", Encoding.UTF8.GetString(decoded.Payload));
        Assert.Contains("\"route\":\"sensor\"", Encoding.Unicode.GetString(
            adapter.Encode(new MessageEnvelope { Route = "sensor", Name = "Reading" })));
        Assert.Throws<ArgumentNullException>(() => adapter.Decode(null!));
    }

    private static QueuedOutboundMessage Queued(string route) => new(Envelope(route));

    private static MessageEnvelope Envelope(string route) => new() { Route = route, Name = route };
}
