# Implement SQLite VACUUM Command in BackupService

## Ticket ID
PH10-T06

## Ticket Title
Implement SQLite VACUUM Command for Periodic Database Maintenance in `BackupService`

## Description & Scope

Add SQLite VACUUM command execution to the existing `BackupService` class (created across PH10-T01 through PH10-T05). The VACUUM command rebuilds the database file from scratch, reclaiming unused space left behind by frequent create/delete operations and preventing long-term database bloat.

The VACUUM operation must run at a configurable interval defined by `VacuumIntervalDays` in the Backup configuration section of `appsettings.json` (default: 1 day). It executes atomically within the backup cycle, before the file copy step, ensuring that backups capture the compacted database rather than the bloated one.

**In Scope:**
- Add a VACUUM tracking mechanism to determine when the last VACUUM ran and whether enough time has elapsed for another run
- Implement `ExecuteVacuumAsync` method that runs `VACUUM` via EF Core's `Database.ExecuteSqlRaw()` within a transaction scope
- Integrate VACUUM execution into the backup cycle in `PerformBackupAsync`, running before file copy
- Read `VacuumIntervalDays` from `IOptions<BackupConfig>` configuration
- Add structured logging for VACUUM execution (start, success, failure)

**Out of Scope:**
- PRAGMA integrity_check implementation (PH10-T07)
- DI registration in Program.cs (PH10-T08)
- Configuration changes — `VacuumIntervalDays` is already defined in PH5-T01
- Changes to file copy logic, retention policy, or timer behavior

## Implementation Steps

### Phase 1: Add VACUUM State Tracking Fields

- Step 1. In `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add private readonly fields for tracking the last VACUUM execution time and reading the configured interval from config:

```csharp
private readonly DateTime _lastVacuumTime;
private readonly int _vacuumIntervalDays;
```

Initialize `_lastVacuumTime` to `DateTime.MinValue` in the constructor (indicating no prior VACUUM has run), and read `_vacuumIntervalDays` from `_config.Value.VacuumIntervalDays`:

```csharp
_lastVacuumTime = DateTime.MinValue;
_vacuumIntervalDays = _config.Value.VacuumIntervalDays;
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement VACUUM Execution Method

- Step 2. In `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a private method `ExecuteVacuumAsync` that performs the SQLite VACUUM command using EF Core's raw SQL execution. The method must:
  - Create a new scope for `AppDbContext` to ensure a fresh context is used (not shared with other operations)
  - Execute `VACUUM` via `context.Database.ExecuteSqlRaw("VACUUM")` within a transaction
  - Update `_lastVacuumTime = DateTime.UtcNow` on success
  - Log the operation at Information level on success, Warning level on failure

```csharp
private async Task ExecuteVacuumAsync(CancellationToken cancellationToken)
{
    _logger.LogInformation("Starting SQLite VACUUM maintenance...");

    try
    {
        // Use a scoped context to avoid interfering with other operations
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.ExecuteSqlRawAsync("VACUUM", cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        _lastVacuumTime = DateTime.UtcNow;
        _logger.LogInformation("SQLite VACUUM completed successfully.");
    }
    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
    {
        _logger.LogWarning(ex, "SQLite VACUUM failed. Backup will continue without VACUUM this cycle.");
    }
}
```

This method is fault-tolerant: if VACUUM fails (e.g., due to a locked database), the backup cycle continues without aborting. The `ExecuteSqlRaw` method is the correct EF Core API for non-querying SQL commands in .NET 10, replacing the deprecated `ExecuteSqlCommand`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Integrate VACUUM into Backup Cycle

- Step 3. In the `PerformBackupAsync` method of `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a check before the file copy step to determine whether VACUUM should run based on elapsed time since the last execution. Insert this logic at the start of the backup cycle, before any file operations:

```csharp
// Check if VACUUM is due based on configured interval
var timeSinceLastVacuum = DateTime.UtcNow - _lastVacuumTime;
bool vacuumDue = _lastVacuumTime == DateTime.MinValue || timeSinceLastVacuum.TotalDays >= _vacuumIntervalDays;

if (vacuumDue)
{
    await ExecuteVacuumAsync(cancellationToken);
}
else
{
    _logger.LogDebug("VACUUM not due. Last run: {LastVacuumTime}, Interval: {Interval} days.", _lastVacuumTime, _vacuumIntervalDays);
}
```

This ensures VACUUM runs only when the configured interval has elapsed, and always runs on the first backup cycle (when `_lastVacuumTime` is `DateTime.MinValue`). The VACUUM executes before file copy so that the backup captures the compacted database.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build and Verify Compilation

- Step 4. Build the entire solution to confirm that all changes compile without errors:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the VACUUM integration is syntactically correct, properly typed, and integrates cleanly with the existing `BackupService` methods including `PerformBackupAsync`.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm that `_lastVacuumTime` and `_vacuumIntervalDays` fields are declared and initialized in the constructor.
- Verification Step 2. Confirm that `ExecuteVacuumAsync` method exists, uses `context.Database.ExecuteSqlRawAsync("VACUUM")`, runs within a scoped service provider, and updates `_lastVacuumTime` on success.
- Verification Step 3. Verify that `PerformBackupAsync` includes the VACUUM due-check logic before file copy operations, using `_vacuumIntervalDays` from config to determine whether to run.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 5. Review that `ExecuteVacuumAsync` catches exceptions gracefully (non-aborting) so a failed VACUUM does not prevent the backup from completing.

## Depends On
PH10-T05 (Implement Cross-Platform Path Handling — the BackupService class must exist with all core methods including `PerformBackupAsync`, cross-platform path resolution, and file copy logic before VACUUM can be integrated into the cycle)

## References
- [Microsoft Learn - ExecuteSqlRaw](https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.relationaldatabasefacadeextensions.executesqlraw?view=efcore-10.0) — Executes raw SQL commands against the database; the correct API for VACUUM in EF Core .NET 10 (replaces deprecated `ExecuteSqlCommand`).
- [Microsoft Learn - Executing raw SQL commands with EF Core](https://learn.microsoft.com/ef/core/querying/raw-sql) — Best practices for raw SQL execution including scoped contexts and transaction handling.
- [SQLite Documentation - VACUUM](https://www.sqlite.org/lang_vacuum.html) — Rebuilds the database file, reclaiming unused space and defragmenting pages. Runs within a transaction by default in SQLite 3.16+.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines VACUUM requirements including configurable interval (default daily) and execution before file copy.
- Consideration: VACUUM in SQLite acquires an exclusive lock on the database. If concurrent operations are active, it may fail with "database is locked". The implementation must handle this gracefully without aborting the backup cycle.
- Evaluation: Using `ExecuteSqlRawAsync` over `ExecuteSqlInterpolated` for VACUUM because there are no user-supplied parameters — the command is a static string literal, eliminating SQL injection risk while avoiding unnecessary parameter overhead.

## Technology
C#, .NET 10, ASP.NET Core Hosted Service, SQLite, Entity Framework Core, Azure Aspire, System.IO
