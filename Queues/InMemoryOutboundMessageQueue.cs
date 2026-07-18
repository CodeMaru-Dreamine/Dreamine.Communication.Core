using Dreamine.Communication.Abstractions.Options;

namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \if KO
/// <para>연결이 끊긴 동안 송신 대기 메시지를 메모리에 순서대로 보관합니다.</para>
/// \endif
/// \if EN
/// <para>Stores pending outbound messages in memory in queue order while disconnected.</para>
/// \endif
/// </summary>
public sealed class InMemoryOutboundMessageQueue : IOutboundMessageQueue
{
    /// <summary>
    /// \if KO
    /// <para>sync 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the sync value.</para>
    /// \endif
    /// </summary>
    private readonly object _sync = new();
    /// <summary>
    /// \if KO
    /// <para>messages 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the messages value.</para>
    /// \endif
    /// </summary>
    private readonly LinkedList<QueuedOutboundMessage> _messages = new();
    /// <summary>
    /// \if KO
    /// <para>options 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the options value.</para>
    /// \endif
    /// </summary>
    private readonly OutboundQueueOptions _options;

    /// <summary>
    /// \if KO
    /// <para>지정한 용량 및 초과 처리 설정으로 메모리 큐를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes the in-memory queue with capacity and overflow settings.</para>
    /// \endif
    /// </summary>
    /// <param name="options">
    /// \if KO
    /// <para>큐 용량과 초과 처리 설정입니다. <see langword="null"/>이면 기본값을 사용합니다.</para>
    /// \endif
    /// \if EN
    /// <para>The capacity and overflow settings; <see langword="null"/> uses defaults.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// \if KO
    /// <para>최대 큐 크기가 0 이하인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the maximum queue size is zero or negative.</para>
    /// \endif
    /// </exception>
    public InMemoryOutboundMessageQueue(OutboundQueueOptions? options = null)
    {
        _options = options ?? new OutboundQueueOptions();

        if (_options.MaxQueueSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "MaxQueueSize must be greater than zero.");
        }
    }

    /// <summary>
    /// \if KO
    /// <para>현재 큐에 저장된 메시지 수를 스레드 안전하게 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the number of queued messages in a thread-safe manner.</para>
    /// \endif
    /// </summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _messages.Count;
            }
        }
    }

    /// <summary>
    /// \if KO
    /// <para>메시지를 큐 뒤쪽에 추가하며, 설정에 따라 가득 찬 큐의 가장 오래된 항목을 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Adds a message to the back, optionally dropping the oldest item when full.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>저장할 송신 대기 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The pending outbound message to store.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>추가 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel enqueueing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 추가 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed value task representing enqueueing.</para>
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
    /// <para>큐가 가득 찼고 오래된 메시지 제거가 비활성화된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the queue is full and dropping old messages is disabled.</para>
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
    public ValueTask EnqueueAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            EnsureCapacityForAddToBack();
            _messages.AddLast(message);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// \if KO
    /// <para>재시도할 메시지를 큐 앞쪽에 다시 추가하며 필요하면 뒤쪽 항목을 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Returns a retry message to the front, dropping a back item when configured and necessary.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>큐 앞쪽에 다시 저장할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to return to the front.</para>
    /// \endif
    /// </param>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>추가 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel enqueueing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>완료된 비동기 앞쪽 추가 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A completed value task representing front-enqueueing.</para>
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
    /// <para>큐가 가득 찼고 오래된 메시지 제거가 비활성화된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the queue is full and dropping old messages is disabled.</para>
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
    public ValueTask EnqueueFrontAsync(
        QueuedOutboundMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            EnsureCapacityForAddToFront();
            _messages.AddFirst(message);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// \if KO
    /// <para>큐에서 가장 오래된 메시지를 제거해 반환합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Removes and returns the oldest queued message.</para>
    /// \endif
    /// </summary>
    /// <param name="cancellationToken">
    /// \if KO
    /// <para>꺼내기 작업 취소 요청을 감시하는 토큰입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A token used to observe requests to cancel dequeueing.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>제거한 메시지이며, 큐가 비어 있으면 <see langword="null"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The removed message, or <see langword="null"/> when empty.</para>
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
    public ValueTask<QueuedOutboundMessage?> TryDequeueAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (_messages.First is null)
            {
                return ValueTask.FromResult<QueuedOutboundMessage?>(null);
            }

            var message = _messages.First.Value;
            _messages.RemoveFirst();

            return ValueTask.FromResult<QueuedOutboundMessage?>(message);
        }
    }

    /// <summary>
    /// \if KO
    /// <para>큐에 저장된 모든 메시지를 스레드 안전하게 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Removes all queued messages in a thread-safe manner.</para>
    /// \endif
    /// </summary>
    public void Clear()
    {
        lock (_sync)
        {
            _messages.Clear();
        }
    }

    /// <summary>
    /// \if KO
    /// <para>큐 뒤쪽에 항목을 추가할 공간을 확보하고 설정에 따라 가장 오래된 항목을 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Ensures capacity for a back insertion, dropping the oldest item when configured.</para>
    /// \endif
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>큐가 가득 찼고 항목 제거가 비활성화된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the queue is full and dropping items is disabled.</para>
    /// \endif
    /// </exception>
    private void EnsureCapacityForAddToBack()
    {
        if (_messages.Count < _options.MaxQueueSize)
        {
            return;
        }

        if (!_options.DropOldestWhenFull)
        {
            throw new InvalidOperationException("Outbound message queue is full.");
        }

        _messages.RemoveFirst();
    }

    /// <summary>
    /// \if KO
    /// <para>큐 앞쪽에 항목을 추가할 공간을 확보하고 설정에 따라 가장 최근 항목을 제거합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Ensures capacity for a front insertion, dropping the newest item when configured.</para>
    /// \endif
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// \if KO
    /// <para>큐가 가득 찼고 항목 제거가 비활성화된 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when the queue is full and dropping items is disabled.</para>
    /// \endif
    /// </exception>
    private void EnsureCapacityForAddToFront()
    {
        if (_messages.Count < _options.MaxQueueSize)
        {
            return;
        }

        if (!_options.DropOldestWhenFull)
        {
            throw new InvalidOperationException("Outbound message queue is full.");
        }

        _messages.RemoveLast();
    }
}
