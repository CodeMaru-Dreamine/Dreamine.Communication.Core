using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \brief 연결 끊김 상태에서 보관되는 송신 대기 메시지입니다.
/// </summary>
public sealed class QueuedOutboundMessage
{
    /// <summary>
    /// \brief QueuedOutboundMessage 클래스의 새 인스턴스를 초기화합니다.
    /// </summary>
    /// <param name="message">보관할 메시지입니다.</param>
    public QueuedOutboundMessage(MessageEnvelope message)
        : this(message, DateTimeOffset.UtcNow, 0, null)
    {
    }

    /// <summary>
    /// \brief QueuedOutboundMessage 클래스의 새 인스턴스를 초기화합니다.
    /// </summary>
    /// <param name="message">보관할 메시지입니다.</param>
    /// <param name="enqueuedAt">큐에 저장된 시각입니다.</param>
    /// <param name="attemptCount">전송 시도 횟수입니다.</param>
    /// <param name="lastError">마지막 오류 메시지입니다.</param>
    public QueuedOutboundMessage(
        MessageEnvelope message,
        DateTimeOffset enqueuedAt,
        int attemptCount,
        string? lastError)
    {
        Message = message ?? throw new ArgumentNullException(nameof(message));
        EnqueuedAt = enqueuedAt;
        AttemptCount = attemptCount;
        LastError = lastError;
    }

    /// <summary>
    /// \brief 보관된 메시지입니다.
    /// </summary>
    public MessageEnvelope Message { get; }

    /// <summary>
    /// \brief 큐에 저장된 시각입니다.
    /// </summary>
    public DateTimeOffset EnqueuedAt { get; }

    /// <summary>
    /// \brief 전송 시도 횟수입니다.
    /// </summary>
    public int AttemptCount { get; }

    /// <summary>
    /// \brief 마지막 전송 실패 메시지입니다.
    /// </summary>
    public string? LastError { get; }

    /// <summary>
    /// \brief 지정한 만료 시간 기준으로 메시지가 만료되었는지 확인합니다.
    /// </summary>
    /// <param name="maxAge">최대 보관 시간입니다.</param>
    /// <param name="now">현재 시각입니다.</param>
    /// <returns>만료되었으면 true, 아니면 false입니다.</returns>
    public bool IsExpired(TimeSpan? maxAge, DateTimeOffset now)
    {
        if (maxAge is null)
        {
            return false;
        }

        return now - EnqueuedAt > maxAge.Value;
    }

    /// <summary>
    /// \brief 전송 실패 정보를 반영한 새 메시지 인스턴스를 생성합니다.
    /// </summary>
    /// <param name="exception">전송 실패 예외입니다.</param>
    /// <returns>전송 실패 정보가 반영된 새 인스턴스입니다.</returns>
    public QueuedOutboundMessage WithFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return new QueuedOutboundMessage(
            Message,
            EnqueuedAt,
            AttemptCount + 1,
            exception.Message);
    }
}
