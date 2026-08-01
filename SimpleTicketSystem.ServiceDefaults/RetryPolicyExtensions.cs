using Microsoft.EntityFrameworkCore.Storage;

namespace SimpleTicketSystem.ServiceDefaults;

public static class RetryPolicyExtensions
{
    public static SqliteRetryingExecutionStrategy CreateSqliteRetryingExecutionStrategy(
        ExecutionStrategyDependencies Dependencies,
        TimeSpan? MaxRetryDelay = null,
        int? MaxRetryCount = null)
    {
        var t_MaxRetryDelay = MaxRetryDelay ?? TimeSpan.FromSeconds(2);
        var t_MaxRetryCount = MaxRetryCount ?? 3;

        return new SqliteRetryingExecutionStrategy(Dependencies, t_MaxRetryDelay, t_MaxRetryCount);
    }
}
