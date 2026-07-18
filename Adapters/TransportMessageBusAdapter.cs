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
/// \if KO
/// <para>메시지 전송 계층을 발행·구독 메시지 버스로 사용할 수 있게 변환합니다.</para>
/// \endif
/// \if EN
/// <para>Adapts a message transport for use as a publish-subscribe message bus.</para>
/// \endif
/// </summary>
public sealed class TransportMessageBusAdapter : IMessageBus, IDisposable
{
    /// <summary>
    /// \if KO
    /// <para>transport 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the transport value.</para>
    /// \endif
    /// </summary>
    private readonly IMessageTransport _transport;
    /// <summary>
    /// \if KO
    /// <para>handlers 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the handlers value.</para>
    /// \endif
    /// </summary>
    private readonly ConcurrentDictionary<string, List<Func<MessageEnvelope, CancellationToken, Task>>> _handlers = new();

    /// <summary>
    /// \if KO
    /// <para>메시지 처리기에서 예상하지 못한 예외가 발생할 때 호출할 콜백을 가져오거나 설정합니다. 기본값은 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets or sets the callback invoked when a message handler throws an unexpected exception; the default is <see langword="null"/>.</para>
    /// \endif
    /// </summary>
    public Action<Exception, string>? OnHandlerError { get; set; }

    /// <summary>
    /// \if KO
    /// <para>지정한 메시지 전송 계층으로 어댑터를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the adapter with the specified message transport.</para>
    /// \endif
    /// </summary>
    /// <param name="transport">
    /// \if KO
    /// <para>연결과 송수신을 담당할 내부 전송 계층입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The inner transport responsible for connection and message transfer.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="transport"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="transport"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public TransportMessageBusAdapter(IMessageTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _transport.MessageReceived += OnMessageReceived;
    }

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층의 현재 연결 상태를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the current connection state of the inner transport.</para>
    /// \endif
    /// </summary>
    public ConnectionState State => _transport.State;

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층의 전송 방식을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the transport kind of the inner transport.</para>
    /// \endif
    /// </summary>
    public TransportKind Kind => _transport.Kind;

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층에 비동기적으로 연결합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously connects the inner transport.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>연결 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the connection.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>내부 전송 계층의 비동기 연결 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous connection task returned by the inner transport.</para>
    /// \endif
    /// </returns>
    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        return _transport.ConnectAsync(cancellationToken);
    }

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층을 통해 메시지를 비동기적으로 발행합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously publishes a message through the inner transport.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>발행할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to publish.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>발행 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel publishing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>내부 전송 계층의 비동기 송신 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous send task returned by the inner transport.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public Task PublishAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        return _transport.SendAsync(message, cancellationToken);
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 라우트에 비동기 메시지 처리기를 등록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Registers an asynchronous message handler for the specified route.</para>
    /// \endif
    /// </summary>
    /// <param name="route">
    /// \if KO
    /// <para>구독할 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route to subscribe to.</para>
    /// \endif
    /// </param>
    /// <param name="handler">
    /// \if KO
    /// <para>수신 메시지를 처리할 비동기 대리자입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous delegate that processes received messages.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>구독 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the subscription.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 구독 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed task representing the subscription operation.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentException">
    /// \if KO
    /// <para><paramref name="route"/>가 비어 있는 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="route"/> is empty.</para>
    /// \endif
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="handler"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="handler"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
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
    /// \if KO
    /// <para>내부 전송 계층의 연결을 비동기적으로 해제합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously disconnects the inner transport.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>연결 해제 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel disconnection.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>내부 전송 계층의 비동기 연결 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous disconnection task returned by the inner transport.</para>
    /// \endif
    /// </returns>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        return _transport.DisconnectAsync(cancellationToken);
    }

    /// <summary>
    /// \if KO
    /// <para>이벤트 구독을 해제하고 내부 전송 계층의 비동기 해제를 대기하지 않고 시작합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Detaches event subscriptions and starts disposal of the inner transport without awaiting it.</para>
    /// \endif
    /// </summary>
    public void Dispose()
    {
        _transport.MessageReceived -= OnMessageReceived;
        _ = _transport.DisposeAsync().AsTask();
    }

    /// <summary>
    /// \if KO
    /// <para>이벤트 구독과 내부 전송 계층 리소스를 비동기적으로 해제합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously releases event subscriptions and inner-transport resources.</para>
    /// \endif
    /// <returns>
    /// \if KO
    /// <para>비동기 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A value task representing asynchronous disposal.</para>
    /// \endif
    /// </returns>
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _transport.MessageReceived -= OnMessageReceived;
        await _transport.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// \if KO
    /// <para>내부 전송 계층에서 수신한 메시지를 해당 라우트에 등록된 처리기들에게 비동기적으로 전달합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously dispatches a message received from the inner transport to handlers registered for its route.</para>
    /// \endif
    /// </summary>
    /// <param name="sender">
    /// \if KO
    /// <para>메시지 수신 이벤트를 발생시킨 객체입니다. 이 구현에서는 사용하지 않습니다.</para>
    /// \endif
    /// \if EN
    /// <para>The object that raised the receive event; this implementation does not use it.</para>
    /// \endif
    /// </param>
    /// <param name="message">
    /// \if KO
    /// <para>등록된 처리기들에게 전달할 수신 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The received message to dispatch to registered handlers.</para>
    /// \endif
    /// </param>
    /// <remarks>
    /// \if KO
    /// <para>이벤트 처리기 시그니처 때문에 <see langword="async"/> <see langword="void"/>를 사용합니다. 처리기 예외는 외부로 전파하지 않고 <see cref="OnHandlerError"/> 콜백으로 전달합니다.</para>
    /// \endif
    /// \if EN
    /// <para>This method uses <see langword="async"/> <see langword="void"/> because it is an event handler. Handler exceptions are forwarded to <see cref="OnHandlerError"/> instead of escaping the event callback.</para>
    /// \endif
    /// </remarks>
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
