# Implement EF Core Retry Policy

## Ticket ID
PH2-T04

## Ticket Title
Implement EF Core Retry Policy with Exponential Backoff and Jitter for SQLite Transient Errors in ServiceDefaults

## Description & Scope

Create a custom `IExecutionStrategy` implementation in the `SimpleTicketSystem.ServiceDefaults` project that provides automatic retry logic for SQLite transient errors (BUSY, LOCKED). The strategy uses exponential backoff with jitter to handle concurrent database access scenarios common in web applications. This is exposed as an extension method so the API project can apply it when configuring its DbContext.

SQLite does not provide a built-in `EnableRetryOnFailure()` like SQL Server. Since EF Core 7+, the RETURNING clause optimization also disables the driver-level automatic retry for busy/locked errors unless WAL mode is enabled. A custom execution strategy ensures robust retry behavior regardless of journal mode configuration.

**In Scope:**
- Create `SqliteRetryingExecutionStrategy` class extending `ExecutionStrategy` with SQLite-specific transient error detection
- Configure 3 retries with exponential backoff and jitter (max delay 2 seconds)
- Create `RetryPolicyExtensions` extension method for easy registration on DbContext options
- Add `Microsoft.Extensions.Resilience` NuGet package for jitter backoff utilities
- Ensure the strategy integrates cleanly with user-initiated transactions via `DbContext.Database.CreateExecutionStrategy()`

**Out of Scope:**
- WAL mode configuration (handled in PH4-T08)
- Health check registration (covered by PH2-T05)
- API project DbContext registration (covered in Phase 4)
- Custom retry for non-SQLite providers

## Implementation Steps

### Phase 1: Package Dependencies

- Step 1. Add the `Microsoft.Extensions.Resilience` NuGet package to the ServiceDefaults project using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package Microsoft.Extensions.Resilience`. This provides `Backoff.DecorrelatedJitterBackoffV2` for jitter-based exponential backoff delays.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Custom Execution Strategy Class

- Step 2. Create a new file `SimpleTicketSystem.ServiceDefaults/SqliteRetryingExecutionStrategy.cs`. Define class `SqliteRetryingExecutionStrategy` that extends `Microsoft.EntityFrameworkCore.Storage.ExecutionStrategy`. Accept constructor parameters for `maxRetryDuration` (TimeSpan, default 2 seconds) and `maxRetryCount` (int, default 3).
- Relevant Skills: csharp-code-style

- Step 3. In `SimpleTicketSystem.ServiceDefaults/SqliteRetryingExecutionStrategy.cs`, override the protected method `ShouldRetryOn(Exception exception)` to detect SQLite transient errors. Check if the exception is a `Microsoft.Data.Sqlite.SqliteException` and its `SqliteErrorCode` property equals `Microsoft.Data.Sqlite.SQLite3Result.Busy` or `Microsoft.Data.Sqlite.SQLite3Result.Locked`. Return `true` for these codes, `false` otherwise.
- Relevant Skills: csharp-code-style

- Step 4. In `SimpleTicketSystem.ServiceDefaults/SqliteRetryingExecutionStrategy.cs`, override the protected method `NextRetryDelay(int retryNumber)` to compute exponential backoff with jitter. Use `Backoff.DecorrelatedJitterBackoffV2(medianFirstRetryDelay: TimeSpan.FromMilliseconds(500), retryCount: maxRetryCount)` from `Microsoft.Extensions.Resilience` and return the delay for the given `retryNumber`. This ensures smooth, evenly distributed retry intervals that prevent thundering herd problems under high concurrency.
- Relevant Skills: csharp-code-style

### Phase 3: Extension Method for Easy Registration

- Step 5. Create a new file `SimpleTicketSystem.ServiceDefaults/RetryPolicyExtensions.cs`. Define a public static class `RetryPolicyExtensions` with a single extension method `UseSqliteRetryingExecutionStrategy<TBuilder>(this TBuilder builder, int? maxRetryCount = null, TimeSpan? maxRetryDelay = null)` where `TBuilder : DbContextOptionsBuilder`. This method calls `builder.ReplaceService<IExecutionStrategyFactory, SqliteRetryingExecutionStrategyFactory>()` or uses the fluent API equivalent to register the custom strategy.
- Relevant Skills: csharp-code-style

- Step 6. In `SimpleTicketSystem.ServiceDefaults/RetryPolicyExtensions.cs`, implement the extension method so that it configures the execution strategy via `builder.UseSqlite(connectionString, sqliteOptions => sqliteOptions.ExecutionStrategy(() => new SqliteRetryingExecutionStrategy(maxRetryDelay ?? TimeSpan.FromSeconds(2), maxRetryCount ?? 3)))`. Note: Since `UseSqlite` is provider-specific and may not be available in a shared library, instead provide the strategy class and a helper that creates an instance. The API project will wire it up using `options.ExecutionStrategy(() => new SqliteRetryingExecutionStrategy(...))` inside its `UseSqlite()` call.
- Relevant Skills: csharp-code-style

### Phase 4: Build Verification

- Step 7. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm zero compilation errors.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm the project compiles with zero errors and zero warnings treated as errors.
- Verification Step 2. Inspect `SimpleTicketSystem.ServiceDefaults/SqliteRetryingExecutionStrategy.cs` and confirm: (a) the class extends `ExecutionStrategy`, (b) `ShouldRetryOn` returns true for `SQLite3Result.Busy` and `SQLite3Result.Locked`, (c) `NextRetryDelay` uses decorrelated jitter backoff, and (d) default parameters are 3 retries with max 2-second delay.
- Verification Step 3. Inspect `SimpleTicketSystem.ServiceDefaults/RetryPolicyExtensions.cs` and confirm the extension method is callable from a `DbContextOptionsBuilder` context for configuring the execution strategy.
- Verification Step 4. (Manual test) Create a temporary console app that references ServiceDefaults, configures a DbContext with SQLite in-memory database using the retry strategy, then execute concurrent writes to trigger a "database locked" error and verify the operation succeeds after retry rather than throwing an exception.

## Depends On
PH1-T06 (Configure Aspire References — the AppHost must be set up so ServiceDefaults is available as a shared library)

## References
- [Microsoft: Connection Resiliency in EF Core](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency) - Official documentation on execution strategies, retry logic, and handling transient database errors.
- [Microsoft: SQLite Database Errors](https://learn.microsoft.com/dotnet/standard/data/sqlite/database-errors) - Details on SQLite locking, busy/locked errors, and built-in timeout behavior in Microsoft.Data.Sqlite.
- [Microsoft: EF Core 7 Breaking Changes - SQLite RETURNING clause](https://learn.microsoft.com/ef/core/what-is-new/ef-core-7.0/breaking-changes#medium-impact-changes) - Explains why automatic retry for busy/locked was lost in EF Core 7+ with the RETURNING clause optimization, and why a custom execution strategy is needed.
- [Microsoft: Resilient Entity Framework Core SQL Connections](https://learn.microsoft.com/dotnet/architecture/microservices/implement-resilient-applications/implement-resilient-entity-framework-core-sql-connections) - Architecture guide on connection resiliency, execution strategies, and explicit transaction handling.
- [Polly: Retry with Jitter](https://github.com/App-vNext/Polly/wiki/Retry-with-jitter) - Best practice for adding jitter to retry delays to prevent thundering herd under high concurrency.
- Consideration: EF Core execution strategies do not support user-initiated transactions (via `BeginTransactionAsync`). Code that uses explicit transactions must wrap operations in `DbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)`. This is documented and will be important for the service layer implementation in Phase 6.
- Consideration: WAL mode (Write-Ahead Logging) significantly reduces busy/locked errors by allowing concurrent reads during writes. The retry strategy is a safety net, not a replacement for WAL mode configuration (handled in PH4-T08).
- Evaluation: Using `Microsoft.Extensions.Resilience` (the .NET-first Polly wrapper) instead of raw `Polly` directly follows the approved library guidelines and provides the `Backoff.DecorrelatedJitterBackoffV2` method for proven jitter-based backoff algorithms.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, Execution Strategy, Exponential Backoff, Jitter, Microsoft.Extensions.Resilience, Azure Aspire ServiceDefaults
