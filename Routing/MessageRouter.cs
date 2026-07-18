using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dreamine.Communication.Abstractions.Interfaces;
using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Routing;

/// <summary>
/// \if KO
/// <para>메시지 라우트별로 등록된 비동기 처리기를 실행하는 기본 라우터입니다.</para>
/// \endif
/// \if EN
/// <para>Provides a default router that invokes asynchronous handlers registered by message route.</para>
/// \endif
/// </summary>
public sealed class MessageRouter : IMessageRouter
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
    /// <para>지정한 라우트에 비동기 메시지 처리기를 등록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Registers an asynchronous message handler for a route.</para>
    /// \endif
    /// </summary>
    /// <param name="route">
    /// \if KO
    /// <para>처리기를 연결할 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route to associate with the handler.</para>
    /// \endif
    /// </param>
    /// <param name="handler">
    /// \if KO
    /// <para>메시지를 처리할 비동기 대리자입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The asynchronous delegate that processes messages.</para>
    /// \endif
    /// </param>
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
    public void Register(
        string route,
        Func<MessageEnvelope, CancellationToken, Task> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(handler);

        var handlers = _handlers.GetOrAdd(
            route,
            _ => new List<Func<MessageEnvelope, CancellationToken, Task>>());

        lock (handlers)
        {
            handlers.Add(handler);
        }
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 라우트에서 특정 메시지 처리기를 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Removes a specific message handler from a route.</para>
    /// \endif
    /// </summary>
    /// <param name="route">
    /// \if KO
    /// <para>처리기가 등록된 라우트입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The route on which the handler is registered.</para>
    /// \endif
    /// </param>
    /// <param name="handler">
    /// \if KO
    /// <para>제거할 처리기입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The handler to remove.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>처리기를 찾아 제거했으면 <see langword="true"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para><see langword="true"/> when the handler was found and removed.</para>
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
    public bool Unregister(
        string route,
        Func<MessageEnvelope, CancellationToken, Task> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(handler);

        if (!_handlers.TryGetValue(route, out var handlers))
        {
            return false;
        }

        lock (handlers)
        {
            var removed = handlers.Remove(handler);

            if (handlers.Count == 0)
            {
                _handlers.TryRemove(route, out _);
            }

            return removed;
        }
    }

    /// <summary>
    /// \if KO
    /// <para>메시지 라우트에 등록된 모든 처리기를 순서대로 비동기 실행합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously invokes all handlers registered for the message route in registration order.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>라우팅할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to route.</para>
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
    /// <para>모든 일치 처리기의 비동기 실행 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A task representing asynchronous execution of all matching handlers.</para>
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
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    public async Task RouteAsync(
        MessageEnvelope message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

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
    /// <para>모든 라우트에서 등록된 메시지 처리기를 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Removes every registered message handler from all routes.</para>
    /// \endif
    /// </summary>
    public void Clear()
    {
        _handlers.Clear();
    }
}
