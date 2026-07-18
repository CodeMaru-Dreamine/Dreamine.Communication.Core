using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dreamine.Communication.Abstractions.Enums;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Buses;

/// <summary>
/// \if KO
/// <para>프로세스 메모리 안에서 라우트별 메시지를 발행하고 구독하는 메시지 버스입니다.</para>
/// \endif
/// \if EN
/// <para>Provides route-based message publishing and subscription within the current process.</para>
/// \endif
/// </summary>
public sealed class InMemoryMessageBus : IMessageBus
{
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
    /// <para>메시지 버스의 현재 연결 상태를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the current connection state of the message bus.</para>
    /// \endif
    /// </summary>
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    /// <summary>
    /// \if KO
    /// <para>메모리 내부 전송 방식을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the in-memory transport kind.</para>
    /// \endif
    /// </summary>
    public TransportKind Kind => TransportKind.InMemory;

    /// <summary>
    /// \if KO
    /// <para>메모리 메시지 버스를 연결 상태로 전환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Transitions the in-memory message bus to the connected state.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>연결 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the connection operation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 연결 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed task representing the connection operation.</para>
    /// \endif
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        State = ConnectionState.Connected;
        return Task.CompletedTask;
    }

    /// <summary>
    /// \if KO
    /// <para>메시지 라우트에 등록된 모든 처리기에 메시지를 비동기적으로 발행합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously publishes a message to every handler registered for its route.</para>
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
    /// <para>처리기 실행 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel handler execution.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>등록된 처리기의 비동기 실행 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing asynchronous execution of the registered handlers.</para>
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
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>메시지 버스가 연결되지 않은 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the message bus is not connected.</para>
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
    public async Task PublishAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (State != ConnectionState.Connected)
        {
            throw new InvalidOperationException("The message bus is not connected.");
        }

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
            cancellationToken.ThrowIfCancellationRequested();
            await handler(message, cancellationToken).ConfigureAwait(false);
        }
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
    /// <para>구독할 메시지 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message route to subscribe to.</para>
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
    /// <para>구독 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the subscription operation.</para>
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
    /// <para>메모리 메시지 버스를 연결 해제 상태로 전환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Transitions the in-memory message bus to the disconnected state.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>연결 해제 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the disconnection operation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 연결 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed task representing the disconnection operation.</para>
    /// \endif
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        State = ConnectionState.Disconnected;
        return Task.CompletedTask;
    }

    /// <summary>
    /// \if KO
    /// <para>등록된 처리기를 제거하고 버스를 연결 해제 상태로 전환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Clears registered handlers and transitions the bus to the disconnected state.</para>
    /// \endif
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 해제 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed value task representing asynchronous disposal.</para>
    /// \endif
    /// </returns>
    /// </summary>
    public ValueTask DisposeAsync()
    {
        _handlers.Clear();
        State = ConnectionState.Disconnected;
        return ValueTask.CompletedTask;
    }
}
