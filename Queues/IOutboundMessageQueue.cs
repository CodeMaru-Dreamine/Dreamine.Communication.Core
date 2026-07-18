namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \if KO
/// <para>연결이 끊긴 동안 송신 메시지를 보관하고 다시 꺼내는 큐 계약입니다.</para>
/// \endif
/// \if EN
/// <para>Defines a queue that retains and retrieves outbound messages while disconnected.</para>
/// \endif
/// </summary>
public interface IOutboundMessageQueue
{
    /// <summary>
    /// \if KO
    /// <para>현재 큐에 저장된 메시지 수를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the number of messages currently stored in the queue.</para>
    /// \endif
    /// </summary>
    int Count { get; }

    /// <summary>
    /// \if KO
    /// <para>메시지를 큐의 뒤쪽에 비동기적으로 추가합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously adds a message to the back of the queue.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>큐에 저장할 송신 대기 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The pending outbound message to store.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>추가 작업의 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the enqueue operation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 추가 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A value task that represents the asynchronous enqueue operation.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    ValueTask EnqueueAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \if KO
    /// <para>재시도할 메시지를 큐의 앞쪽에 비동기적으로 다시 추가합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously returns a message to the front of the queue for retry.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>큐 앞쪽에 다시 저장할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to return to the front of the queue.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>추가 작업의 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the enqueue operation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>비동기 앞쪽 추가 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A value task that represents the asynchronous front-enqueue operation.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    ValueTask EnqueueFrontAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \if KO
    /// <para>큐에서 가장 오래된 메시지를 비동기적으로 제거해 반환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Asynchronously removes and returns the oldest message in the queue.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>꺼내기 작업의 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel the dequeue operation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>제거한 메시지이며, 큐가 비어 있으면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The removed message, or <see langword="null"/> when the queue is empty.</para>
    /// \endif
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// \if KO
    /// <para>작업 취소가 요청된 경우 발생할 수 있습니다.</para>
    /// \endif
    /// \if EN
    /// <para>May be thrown when cancellation is requested.</para>
    /// \endif
    /// </exception>
    ValueTask<QueuedOutboundMessage?> TryDequeueAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \if KO
    /// <para>큐에 저장된 모든 메시지를 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Removes all messages stored in the queue.</para>
    /// \endif
    /// </summary>
    void Clear();
}
