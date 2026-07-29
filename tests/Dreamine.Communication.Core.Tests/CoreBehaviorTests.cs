using System.Text;
using Dreamine.Communication.Abstractions.Models;
using Dreamine.Communication.Core.Framing;
using Dreamine.Communication.Core.Protocols;
using Dreamine.Communication.Core.Serialization;
using Xunit;

namespace Dreamine.Communication.Core.Tests;

public sealed class CoreBehaviorTests
{
    [Fact]
    public async Task LengthPrefixedCodec_RoundTripsPayload()
    {
        var codec = new LengthPrefixedMessageFrameCodec();
        var expected = Encoding.UTF8.GetBytes("Dreamine 통신");
        await using var stream = new MemoryStream();

        await codec.WriteFrameAsync(stream, expected);
        stream.Position = 0;

        Assert.Equal(expected, await codec.ReadFrameAsync(stream));
    }

    [Fact]
    public async Task LengthPrefixedCodec_RejectsOversizedPayload()
    {
        var codec = new LengthPrefixedMessageFrameCodec(2);
        await using var stream = new MemoryStream();

        await Assert.ThrowsAsync<InvalidDataException>(
            () => codec.WriteFrameAsync(stream, [1, 2, 3]));
    }

    [Fact]
    public void PlainTextAdapter_DecodesExternalTextAsUtf8Envelope()
    {
        var adapter = new PlainTextProtocolAdapter(
            Encoding.Unicode,
            "device.receive",
            "DeviceMessage");

        var message = adapter.Decode(Encoding.Unicode.GetBytes("안녕하세요"));

        Assert.Equal("device.receive", message.Route);
        Assert.Equal("DeviceMessage", message.Name);
        Assert.Equal("안녕하세요", Encoding.UTF8.GetString(message.Payload));
        Assert.Equal("text/plain", message.Headers["ContentType"]);
    }

    [Fact]
    public void PlainTextAdapter_EncodesUtf8EnvelopeForExternalEncoding()
    {
        var adapter = new PlainTextProtocolAdapter(Encoding.Unicode, "route", "name");
        var message = new MessageEnvelope { Payload = Encoding.UTF8.GetBytes("hello") };

        Assert.Equal("hello", Encoding.Unicode.GetString(adapter.Encode(message)));
    }

    [Fact]
    public void JsonSerializer_RoundTripsEnvelope()
    {
        var serializer = new JsonMessageSerializer();
        var expected = new MessageEnvelope
        {
            Name = "sample",
            Route = "sample.route",
            Payload = [1, 2, 3],
            Headers = new Dictionary<string, string> { ["trace"] = "abc" }
        };

        var actual = serializer.Deserialize(serializer.Serialize(expected));

        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.Route, actual.Route);
        Assert.Equal(expected.Payload, actual.Payload);
        Assert.Equal("abc", actual.Headers["trace"]);
    }

    [Fact]
    public void LengthPrefixedCodec_RejectsInvalidMaximum()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LengthPrefixedMessageFrameCodec(0));
    }
}
