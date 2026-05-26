using Dreamine.Communication.Abstractions.Options;

namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \brief 메모리 기반 송신 대기 큐입니다.
/// </summary>
public sealed class InMemoryOutboundMessageQueue : IOutboundMessageQueue
{
    private readonly object _sync = new();
    private readonly LinkedList<QueuedOutboundMessage> _messages = new();
    private readonly OutboundQueueOptions _options;

    /// <summary>
    /// \brief InMemoryOutboundMessageQueue 클래스의 새 인스턴스를 초기화합니다.
    /// </summary>
    /// <param name="options">송신 큐 설정입니다.</param>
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
    /// \brief 현재 큐에 저장된 메시지 개수입니다.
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
    /// \brief 메시지를 큐의 뒤쪽에 추가합니다.
    /// </summary>
    /// <param name="message">저장할 메시지입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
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
    /// \brief 메시지를 큐의 앞쪽에 다시 추가합니다.
    /// </summary>
    /// <param name="message">다시 저장할 메시지입니다.</param>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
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
    /// \brief 큐에서 가장 오래된 메시지를 꺼냅니다.
    /// </summary>
    /// <param name="cancellationToken">취소 토큰입니다.</param>
    /// <returns>꺼낸 메시지입니다. 큐가 비어 있으면 null입니다.</returns>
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
    /// \brief 큐를 비웁니다.
    /// </summary>
    public void Clear()
    {
        lock (_sync)
        {
            _messages.Clear();
        }
    }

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
