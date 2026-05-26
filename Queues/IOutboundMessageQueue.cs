namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \brief 연결 끊김 상태에서 송신 메시지를 보관하는 큐 계약입니다.
/// </summary>
public interface IOutboundMessageQueue
{
    /// <summary>
    /// \brief 현재 큐에 저장된 메시지 개수입니다.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// \brief 메시지를 큐의 뒤쪽에 추가합니다.
    /// </summary>
    /// <param name="message">저장할 메시지입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    ValueTask EnqueueAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \brief 메시지를 큐의 앞쪽에 다시 추가합니다.
    /// </summary>
    /// <param name="message">다시 저장할 메시지입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    ValueTask EnqueueFrontAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \brief 큐에서 가장 오래된 메시지를 꺼냅니다.
    /// </summary>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    /// <returns>꺼낸 메시지입니다. 큐가 비어 있으면 null입니다.</returns>
    ValueTask<QueuedOutboundMessage?> TryDequeueAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// \brief 큐를 비웁니다.
    /// </summary>
    void Clear();
}
