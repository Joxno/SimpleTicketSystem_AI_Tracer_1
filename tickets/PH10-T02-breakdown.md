# Implement Periodic Backup Timer

## Ticket ID
PH10-T02

## Ticket Title
Implement `PeriodicTimer` in `BackupService` to Trigger Backup Cycles at Configurable Intervals

## Description & Scope

Add a periodic timer to the existing `BackupService` class (created in PH10-T01) that fires at configurable intervals and triggers a backup cycle. The timer interval is read from the `BackupConfig` via `IOptions<BackupConfig>`, with a default of 30 minutes as specified by the system design specification (SDS section 8.3).

This ticket focuses solely on the timer infrastructure — creating, starting, and disposing the `PeriodicTimer`. It does not implement any backup logic inside the cycle; that is deferred to subsequent tickets (PH10-T03 through PH10-T07). The timer loop must properly handle cancellation via `CancellationToken` and dispose of the timer on service shutdown.

**In Scope:**
- Add a private `PeriodicTimer` field to `BackupService`
- Initialize the timer in `StartAsync` using the interval from `BackupConfig` (default 30 minutes)
- Implement a `while` loop that awaits `WaitForNextTickAsync` and calls `PerformBackupAsync` on each tick
- Dispose the timer in `StopAsync` to stop the loop cleanly
- Add structured logging for timer start, tick, and shutdown events

**Out of Scope:**
- File copy logic for DB + WAL + SHM (PH10-T03)
- Rolling retention policy (PH10-T04)
- Cross-platform path handling details (PH10-T05)
- SQLite VACUUM command (PH10-T06)
- PRAGMA integrity_check (PH10-T07)
- DI registration in Program.cs (PH10-T08)

## Implementation Steps

### Phase 1: Add PeriodicTimer Field to BackupService

- Step 1. In `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a private field for the `PeriodicTimer` and a private field for the cancellation token source that controls the timer lifecycle:

```csharp
private PeriodicTimer? _timer;
private CancellationTokenSource? _cts;
```

Place these fields after the existing `_logger` and `_config` fields. The `PeriodicTimer` is nullable because it is created in `StartAsync` and disposed in `StopAsync`. The `CancellationTokenSource` provides explicit cancellation control for graceful shutdown.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 2: Add Using Directive for System.Threading

- Step 2. Add the required using directive at the top of `SimpleTicketSystem.AppHost/Services/BackupService.cs`:

```csharp
using System.Threading;
```

The `PeriodicTimer` class lives in `System.Threading`. Verify that this using is not already present before adding it to avoid duplicate imports.

- Relevant Skills: csharp-code-style

### Phase 3: Implement Timer Initialization and Loop in StartAsync

- Step 3. Replace the placeholder `StartAsync` method in `SimpleTicketSystem.AppHost/Services/BackupService.cs` with a proper implementation that creates the timer, reads the interval from config, and starts an async loop. Update the method as follows:

```csharp
/// <inheritdoc />
public async Task StartAsync(CancellationToken cancellationToken)
{
    _logger.LogInformation("Starting backup service...");
    
    var intervalMinutes = _config.Value.IntervalMinutes;
    var interval = TimeSpan.FromMinutes(intervalMinutes);
    _logger.LogInformation("Backup interval configured: {IntervalMinutes} minutes", intervalMinutes);

    _cts = new CancellationTokenSource();
    _timer = new PeriodicTimer(interval);

    while (await _timer.WaitForNextTickAsync(_cts.Token))
    {
        _logger.LogInformation("Backup cycle triggered.");
        try
        {
            await PerformBackupAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Backup operation cancelled.");
            break;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during backup cycle.");
        }
    }

    _logger.LogInformation("Backup timer stopped.");
}
```

This implementation reads `IntervalMinutes` from the config (default 30), creates a `PeriodicTimer`, and enters a loop that fires on each tick. The `PerformBackupAsync` call is wrapped in try-catch to prevent one failed backup from stopping the entire service. At this stage, `PerformBackupAsync` returns `Task.CompletedTask` (from PH10-T01), so the loop will iterate harmlessly until subsequent tickets add real backup logic.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Implement StopAsync to Dispose Timer and Cancellation Token

- Step 4. Replace the placeholder `StopAsync` method in `SimpleTicketSystem.AppHost/Services/BackupService.cs` with proper cleanup logic:

```csharp
/// <inheritdoc />
public Task StopAsync(CancellationToken cancellationToken)
{
    _logger.LogInformation("Stopping backup service...");
    _cts?.Cancel();
    _timer?.Dispose();
    _cts?.Dispose();
    return Task.CompletedTask;
}
```

Calling `_cts.Cancel()` signals the `WaitForNextTickAsync` call to return `false`, exiting the loop. Then `_timer.Dispose()` releases timer resources, and `_cts.Dispose()` cleans up the cancellation token source. The null-conditional operator (`?.`) ensures safety if `StopAsync` is called before `StartAsync`.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 5: Update Dispose Method to Clean Up Remaining Resources

- Step 5. Update the `Dispose` method in `SimpleTicketSystem.AppHost/Services/BackupService.cs` to ensure any remaining resources are cleaned up as a safety net:

```csharp
public void Dispose()
{
    _timer?.Dispose();
    _cts?.Dispose();
}
```

This provides a secondary cleanup path in case `StopAsync` was not called before the service is garbage-collected. The null-conditional operator prevents null reference exceptions if the timer was never initialized.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 6: Build Solution to Confirm Compilation

- Step 6. Build the entire solution to verify that the updated `BackupService` compiles correctly with all changes:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the `PeriodicTimer` usage is correct, the async/await pattern in `StartAsync` compiles, and the cancellation token integration is valid.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm it has a private `_timer` field of type `PeriodicTimer?` and a `_cts` field of type `CancellationTokenSource?`.
- Verification Step 2. Confirm that `StartAsync` creates a new `PeriodicTimer` with the interval from config, enters a `while` loop awaiting `WaitForNextTickAsync`, and calls `PerformBackupAsync` on each tick inside a try-catch block.
- Verification Step 3. Confirm that `StopAsync` calls `_cts?.Cancel()`, `_timer?.Dispose()`, and `_cts?.Dispose()` for proper cleanup.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

## Depends On
PH10-T01 (Create BackupService Class Structure — the service skeleton with IHostedService lifecycle must exist before adding timer logic)

## References
- [Microsoft Learn - PeriodicTimer Class](https://learn.microsoft.com/dotnet/api/system.threading.periodictimer?view=net-10.0) — Official documentation for `PeriodicTimer` including constructor, `WaitForNextTickAsync`, and disposal semantics.
- [Microsoft Learn - Timers in .NET](https://learn.microsoft.com/dotnet/standard/threading/timers#the-systemthreadingperiodictimer-class) — Comparison of timer types; explains why `PeriodicTimer` is preferred for async periodic work with await-based tick handling.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines the backup interval (default 30 min), rolling retention, and maintenance requirements that this timer will drive.
- Consideration: The `StartAsync` method is declared as `async Task` rather than returning `Task.CompletedTask`. This is necessary because the timer loop runs inside `StartAsync`, not in a separate background thread. ASP.NET Core's hosted service infrastructure supports async `StartAsync` methods that may take time to complete initialization, but the timer loop here effectively blocks until cancellation. Since `PerformBackupAsync` is currently a no-op (returns `Task.CompletedTask`), this is acceptable for now. In later tickets when file copy logic is added, the backup operations will be fast enough not to cause startup delays.
- Evaluation: Using `PeriodicTimer` over `System.Timers.Timer` or `System.Threading.Timer` because it provides await-based tick handling that integrates cleanly with async/await patterns and cancellation tokens, avoiding callback-based complexity and thread pool overhead.

## Technology
C#, .NET 10, System.Threading.PeriodicTimer, ASP.NET Core IHostedService, SQLite, Azure Aspire, Microsoft.Extensions.Options, OpenTelemetry Logging
