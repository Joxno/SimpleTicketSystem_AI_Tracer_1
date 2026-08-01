using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Storage;

namespace SimpleTicketSystem.ServiceDefaults;

public class SqliteRetryingExecutionStrategy : ExecutionStrategy
{
    private const int m_SQLITE_BUSY = 5;
    private const int m_SQLITE_LOCKED = 6;

    private readonly int m_MaxRetryCount;
    private readonly TimeSpan[] m_RetryDelays;

    public SqliteRetryingExecutionStrategy(
        ExecutionStrategyDependencies Dependencies,
        TimeSpan MaxRetryDuration = default,
        int MaxRetryCount = 3)
        : base(Dependencies, MaxRetryCount, MaxRetryDuration == default ? TimeSpan.FromSeconds(2) : MaxRetryDuration)
    {
        m_MaxRetryCount = MaxRetryCount;
        m_RetryDelays = _ComputeJitterBackoffDelays(m_MaxRetryCount, MaxRetryDuration == default ? TimeSpan.FromSeconds(2) : MaxRetryDuration);
    }

    protected override bool ShouldRetryOn(Exception Exception)
        => _IsTransientError(Exception);

    protected override TimeSpan? GetNextDelay(Exception LastException)
    {
        if (!_IsTransientError(LastException))
        {
            return null;
        }

        var t_RetryNumber = ExceptionsEncountered.Count - 1;

        if (t_RetryNumber >= m_MaxRetryCount)
        {
            return null;
        }

        return m_RetryDelays[t_RetryNumber];
    }

    private static bool _IsTransientError(Exception Exception)
        => Exception is SqliteException { SqliteErrorCode: m_SQLITE_BUSY or m_SQLITE_LOCKED };

    private static TimeSpan[] _ComputeJitterBackoffDelays(int RetryCount, TimeSpan MaxDelay)
    {
        var t_Delays = new TimeSpan[RetryCount];
        var t_Random = new Random();

        for (var t_Index = 0; t_Index < RetryCount; t_Index++)
        {
            var t_ExponentialBase = TimeSpan.FromMilliseconds(500 * Math.Pow(2, t_Index));
            var t_JitterFactor = 0.5 + t_Random.NextDouble();
            var t_Delay = t_ExponentialBase * t_JitterFactor;

            t_Delays[t_Index] = t_Delay > MaxDelay ? MaxDelay : t_Delay;
        }

        return t_Delays;
    }
}
