using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dreamine.Communication.Abstractions.Enums;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Adapters;

/// <summary>
/// IMessageTransport를 IMessageBus 형태로 사용하는 어댑터입니다.
/// </summary>
public sealed class TransportMessageBusAdapter : IMessageBus, IDisposable
{
    private readonly IMessageTransport _transport;
    private readonly ConcurrentDictionary<string, List<Func<MessageEnvelope, CancellationToken, Task>>> _handlers = new();

    /// <summary>
    /// Gets or sets the action invoked when a message handler throws an unexpected exception.
    /// Defaults to null (silent). Assign a logging callback to observe failures.
    /// 메시지 핸들러가 예외를 던질 때 호출되는 액션입니다. null이면 무음 처리됩니다.
    /// </summary>
    public Action<Exception, string>? OnHandlerError { get; set; }

    /// <summary>
    /// TransportMessageBusAdapter 클래스의 새 인스턴스를 초기화합니다.
    /// </summary>
    /// <param name="transport">내부에서 사용할 메시지 전송 계층입니다.</param>
    public TransportMessageBusAdapter(IMessageTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _transport.MessageReceived += OnMessageReceived;
    }

    /// <summary>
    /// 메시지 버스의 현재 연결 상태를 가져옵니다.
    /// </summary>
    public ConnectionState State => _transport.State;

    /// <summary>
    /// 메시지 버스 종류를 가져옵니다.
    /// </summary>
    public TransportKind Kind => _transport.Kind;

    /// <summary>
    /// 내부 Transport에 연결합니다.
    /// </summary>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        return _transport.ConnectAsync(cancellationToken);
    }

    /// <summary>
    /// 내부 Transport를 통해 메시지를 발행합니다.
    /// </summary>
    /// <param name="message">발행할 메시지입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    public Task PublishAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        return _transport.SendAsync(message, cancellationToken);
    }

    /// <summary>
    /// 지정한 라우트의 메시지를 구독합니다.
    /// </summary>
    /// <param name="route">구독할 라우트입니다.</param>
    /// <param name="handler">메시지 처리기입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    public Task SubscribeAsync(
        string route,
        Func<MessageEnvelope, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();

        var handlers = _handlers.GetOrAdd(
            route,
            _ => new List<Func<MessageEnvelope, CancellationToken, Task>>());

        lock (handlers)
        {
            handlers.Add(handler);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// 내부 Transport 연결을 해제합니다.
    /// </summary>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return _transport.DisconnectAsync(cancellationToken);
    }

    /// <summary>
    /// 어댑터와 내부 Transport 리소스를 해제합니다. <c>await using</c>을 권장합니다.
    /// 동기 Dispose는 Transport의 비동기 해제를 fire-and-forget으로 처리합니다.
    /// </summary>
    public void Dispose()
    {
        _transport.MessageReceived -= OnMessageReceived;
        _ = _transport.DisposeAsync().AsTask();
    }

    /// <summary>
    /// 어댑터와 내부 Transport 리소스를 비동기로 해제합니다.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _transport.MessageReceived -= OnMessageReceived;
        await _transport.DisposeAsync().ConfigureAwait(false);
    }

    private async void OnMessageReceived(object? sender, MessageEnvelope message)
    {
        try
        {
            if (!_handlers.TryGetValue(message.Route, out var handlers))
            {
                return;
            }

            List<Func<MessageEnvelope, CancellationToken, Task>> snapshot;

            lock (handlers)
            {
                snapshot = new List<Func<MessageEnvelope, CancellationToken, Task>>(handlers);
            }

            foreach (var handler in snapshot)
            {
                await handler(message, CancellationToken.None).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            // Event dispatchers cannot propagate async-void exceptions.
            // Delegate to caller-supplied handler so failures are observable.
            // 이벤트 디스패처는 async void 예외를 전파할 수 없습니다.
            // 호출자가 OnHandlerError를 설정하면 실패를 관찰할 수 있습니다.
            OnHandlerError?.Invoke(ex, message.Route);
        }
    }
}
