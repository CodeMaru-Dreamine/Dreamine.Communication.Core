using Dreamine.Communication.Abstractions.Models;

namespace Dreamine.Communication.Core.Queues;

/// <summary>
/// \if KO
/// <para>연결이 끊긴 동안 큐에 보관되는 송신 대기 메시지와 재시도 상태를 나타냅니다.</para>
/// \endif
/// \if EN
/// <para>Represents a pending outbound message and its retry state while disconnected.</para>
/// \endif
/// </summary>
public sealed class QueuedOutboundMessage
{
    /// <summary>
    /// \if KO
    /// <para>현재 시각에 처음 큐에 들어온 메시지로 <see cref="QueuedOutboundMessage"/>를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes a <see cref="QueuedOutboundMessage"/> as a first-time enqueue at the current time.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>보관할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to retain.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
    public QueuedOutboundMessage(MessageEnvelope message)
        : this(message, DateTimeOffset.UtcNow, 0, null)
    {
    }

    /// <summary>
    /// \if KO
    /// <para>저장 시각과 재시도 정보를 지정하여 <see cref="QueuedOutboundMessage"/>를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes a <see cref="QueuedOutboundMessage"/> with enqueue and retry information.</para>
    /// \endif
    /// </summary>
    /// <param name="message">
    /// \if KO
    /// <para>보관할 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The message to retain.</para>
    /// \endif
    /// </param>
    /// <param name="enqueuedAt">
    /// \if KO
    /// <para>메시지가 처음 큐에 저장된 시각입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The time at which the message was first enqueued.</para>
    /// \endif
    /// </param>
    /// <param name="attemptCount">
    /// \if KO
    /// <para>지금까지 수행한 전송 시도 횟수입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The number of send attempts made so far.</para>
    /// \endif
    /// </param>
    /// <param name="lastError">
    /// \if KO
    /// <para>마지막 전송 실패 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The error message from the most recent send failure.</para>
    /// \endif
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="message"/>가 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="message"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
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
    /// \if KO
    /// <para>보관된 메시지를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the retained message.</para>
    /// \endif
    /// </summary>
    public MessageEnvelope Message { get; }

    /// <summary>
    /// \if KO
    /// <para>메시지가 처음 큐에 저장된 시각을 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the time at which the message was first enqueued.</para>
    /// \endif
    /// </summary>
    public DateTimeOffset EnqueuedAt { get; }

    /// <summary>
    /// \if KO
    /// <para>전송 시도 횟수를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the number of send attempts.</para>
    /// \endif
    /// </summary>
    public int AttemptCount { get; }

    /// <summary>
    /// \if KO
    /// <para>마지막 전송 실패 메시지를 가져옵니다.</para>
    /// \endif
    /// \if EN
    /// <para>Gets the most recent send error message.</para>
    /// \endif
    /// </summary>
    public string? LastError { get; }

    /// <summary>
    /// \if KO
    /// <para>지정한 최대 보관 시간과 현재 시각을 기준으로 메시지의 만료 여부를 확인합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Determines whether the message has expired for a maximum age and current time.</para>
    /// \endif
    /// </summary>
    /// <param name="maxAge">
    /// \if KO
    /// <para>허용할 최대 보관 시간입니다. <see langword="null"/>이면 만료되지 않습니다.</para>
    /// \endif
    /// \if EN
    /// <para>The maximum allowed age; <see langword="null"/> disables expiration.</para>
    /// \endif
    /// </param>
    /// <param name="now">
    /// \if KO
    /// <para>만료 계산에 사용할 현재 시각입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The current time used for the expiration calculation.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>최대 보관 시간을 초과했으면 <see langword="true"/>, 아니면 <see langword="false"/>입니다.</para>
    /// \endif
    /// \if EN
    /// <para><see langword="true"/> when the maximum age is exceeded; otherwise, <see langword="false"/>.</para>
    /// \endif
    /// </returns>
    public bool IsExpired(TimeSpan? maxAge, DateTimeOffset now)
    {
        if (maxAge is null)
        {
            return false;
        }

        return now - EnqueuedAt > maxAge.Value;
    }

    /// <summary>
    /// \if KO
    /// <para>전송 시도 횟수와 마지막 오류를 갱신한 새 큐 메시지를 생성합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Creates a new queued message with an updated attempt count and last error.</para>
    /// \endif
    /// </summary>
    /// <param name="exception">
    /// \if KO
    /// <para>마지막 전송 실패를 나타내는 예외입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The exception that represents the most recent send failure.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>실패 정보가 반영된 새 큐 메시지입니다.</para>
    /// \endif
    /// \if EN
    /// <para>A new queued message containing the failure information.</para>
    /// \endif
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// \if KO
    /// <para><paramref name="exception"/>이 <see langword="null"/>인 경우 발생합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Thrown when <paramref name="exception"/> is <see langword="null"/>.</para>
    /// \endif
    /// </exception>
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
