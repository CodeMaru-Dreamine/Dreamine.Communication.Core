using Dreamine.Communication.Abstractions.Options;

namespace Dreamine.Communication.Core.Resilience;

/// <summary>
/// \brief 재연결 시도 간 대기 시간을 계산합니다.
/// </summary>
public sealed class ReconnectDelayCalculator
{
    private readonly ReconnectPolicy _policy;

    /// <summary>
    /// \brief ReconnectDelayCalculator 클래스의 새 인스턴스를 초기화합니다.
    /// </summary>
    /// <param name="policy">재연결 정책입니다.</param>
    public ReconnectDelayCalculator(ReconnectPolicy? policy = null)
    {
        _policy = policy ?? new ReconnectPolicy();
    }

    /// <summary>
    /// \brief 재시도 횟수에 따른 대기 시간을 계산합니다.
    /// </summary>
    /// <param name="attemptCount">재시도 횟수입니다. 1부터 시작합니다.</param>
    /// <returns>계산된 대기 시간입니다.</returns>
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

    private static TimeSpan NormalizeDelay(TimeSpan delay)
    {
        if (delay <= TimeSpan.Zero)
        {
            return TimeSpan.FromMilliseconds(1);
        }

        return delay;
    }
}
