using Dreamine.Communication.Abstractions.Options;

namespace Dreamine.Communication.Core.Resilience;

/// <summary>
/// \if KO
/// <para>재연결 정책의 지수 백오프 설정으로 재시도 대기 시간을 계산합니다.</para>
/// \endif
/// \if EN
/// <para>Calculates retry delays from the exponential-backoff settings of a reconnection policy.</para>
/// \endif
/// </summary>
public sealed class ReconnectDelayCalculator
{
    /// <summary>
    /// \if KO
    /// <para>policy 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the policy value.</para>
    /// \endif
    /// </summary>
    private readonly ReconnectPolicy _policy;

    /// <summary>
    /// \if KO
    /// <para>지정한 정책으로 <see cref="ReconnectDelayCalculator"/>를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Initializes a <see cref="ReconnectDelayCalculator"/> with the specified policy.</para>
    /// \endif
    /// </summary>
    /// <param name="policy">
    /// \if KO
    /// <para>대기 시간 계산에 사용할 정책입니다. <see langword="null"/>이면 기본 정책을 사용합니다.</para>
    /// \endif
    /// \if EN
    /// <para>The policy used to calculate delays; <see langword="null"/> uses the default policy.</para>
    /// \endif
    /// </param>
    public ReconnectDelayCalculator(ReconnectPolicy? policy = null)
    {
        _policy = policy ?? new ReconnectPolicy();
    }

    /// <summary>
    /// \if KO
    /// <para>지정한 재시도 횟수에 적용할 대기 시간을 계산합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Calculates the delay to apply for the specified retry attempt.</para>
    /// \endif
    /// </summary>
    /// <param name="attemptCount">
    /// \if KO
    /// <para>1부터 시작하는 재시도 횟수입니다. 1 이하의 값은 최초 대기 시간으로 처리합니다.</para>
    /// \endif
    /// \if EN
    /// <para>The one-based retry attempt; values of one or less use the initial delay.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>1밀리초 이상이며 정책의 최대 대기 시간을 넘지 않는 계산 결과입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The calculated delay, at least one millisecond and no greater than the policy maximum.</para>
    /// \endif
    /// </returns>
    public TimeSpan Calculate(int attemptCount)
    {
        if (attemptCount <= 1)
        {
            return NormalizeDelay(_policy.InitialDelay);
        }

        var initialMilliseconds = Math.Max(1, _policy.InitialDelay.TotalMilliseconds);
        var factor = Math.Max(1, _policy.BackoffFactor);
        var calculatedMilliseconds = initialMilliseconds * Math.Pow(factor, attemptCount - 1);
        var maxMilliseconds = Math.Max(
            initialMilliseconds,
            _policy.MaxDelay.TotalMilliseconds);

        var finalMilliseconds = Math.Min(calculatedMilliseconds, maxMilliseconds);

        return TimeSpan.FromMilliseconds(finalMilliseconds);
    }

    /// <summary>
    /// \if KO
    /// <para>대기 시간을 최소 1밀리초의 양수 값으로 정규화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Normalizes a delay to a positive value of at least one millisecond.</para>
    /// \endif
    /// </summary>
    /// <param name="delay">
    /// \if KO
    /// <para>정규화할 대기 시간입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The delay to normalize.</para>
    /// \endif
    /// </param>
    /// <returns>
    /// \if KO
    /// <para>정규화된 양수 대기 시간입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The normalized positive delay.</para>
    /// \endif
    /// </returns>
    private static TimeSpan NormalizeDelay(TimeSpan delay)
    {
        if (delay <= TimeSpan.Zero)
        {
            return TimeSpan.FromMilliseconds(1);
        }

        return delay;
    }
}
