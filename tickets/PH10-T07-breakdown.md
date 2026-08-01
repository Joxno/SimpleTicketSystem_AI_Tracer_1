# Implement PRAGMA integrity_check in BackupService

## Ticket ID
PH10-T07

## Ticket Title
Implement SQLite `PRAGMA integrity_check` for Database Integrity Validation in `BackupService`

## Description & Scope

Add SQLite `PRAGMA integrity_check` execution to the existing `BackupService` class (created across PH10-T01 through PH10-T06). The integrity check validates the structural consistency of the SQLite database file by examining internal B-tree structures, cross-references, and link integrity. It runs during each backup cycle — but only when enabled via the `RunIntegrityCheck` configuration flag (default: `true`) — and logs any detected issues at Warning level for early intervention.

The integrity check executes after VACUUM maintenance (if VACUUM ran) and before file copy, ensuring that backups capture a structurally sound database state. If corruption is detected, the backup cycle continues without aborting — the corrupted state is still backed up as a last-resort recovery point.

**In Scope:**
- Implement `RunIntegrityCheckAsync` method that executes `PRAGMA integrity_check` via EF Core's `Database.SqlQueryRaw<string>()` within a scoped context
- Read `RunIntegrityCheck` from `IOptions<BackupConfig>` configuration to gate execution
- Integrate integrity check into the backup cycle in `PerformBackupAsync`, running after VACUUM and before file copy
- Log results: Information level on clean database, Warning level per-line on detected issues
- Add structured logging for integrity check execution (start, success with status, failure)

**Out of Scope:**
- Automatic repair of corrupted databases — the service only detects and logs issues
- Changes to VACUUM logic, file copy logic, retention policy, or timer behavior
- DI registration in Program.cs (PH10-T08)
- Configuration changes — `RunIntegrityCheck` is already defined in PH5-T01

## Implementation Steps

### Phase 1: Implement Integrity Check Execution Method

- Step 1. In `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a private method `RunIntegrityCheckAsync` that performs the SQLite `PRAGMA integrity_check` using EF Core's raw SQL query execution. The method must:
  - Create a new scope for `AppDbContext` to ensure a fresh context is used (not shared with other operations)
  - Execute `PRAGMA integrity_check` via `context.Database.SqlQueryRaw<string>("PRAGMA integrity_check")` and collect the results
  - If the result contains only `"ok"`, log at Information level confirming database integrity
  - If the result contains any lines other than `"ok"`, log each line at Warning level as a detected issue
  - Log failures (exceptions) at Warning level without aborting the backup cycle

```csharp
private async Task RunIntegrityCheckAsync(CancellationToken cancellationToken)
{
    _logger.LogInformation("Starting SQLite PRAGMA integrity_check...");

    try
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var results = await context.Database.SqlQueryRaw<string>("PRAGMA integrity_check").ToListAsync(cancellationToken);

            foreach (var line in results)
            {
                if (line.Trim().Equals("ok", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("SQLite PRAGMA integrity_check passed: database is structurally valid.");
                }
                else
                {
                    _logger.LogWarning("SQLite PRAGMA integrity_check detected issue: {IssueDetails}", line);
                }
            }
        }
    }
    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
    {
        _logger.LogWarning(ex, "SQLite PRAGMA integrity_check failed. Backup will continue without integrity verification this cycle.");
    }
}
```

This method is fault-tolerant: if the integrity check fails (e.g., due to a locked database or severe corruption preventing query execution), the backup cycle continues without aborting. The `SqlQueryRaw` method is the correct EF Core API for raw SQL queries returning scalar results in .NET 10, replacing the deprecated `SqlQuery`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Integrate Integrity Check into Backup Cycle

- Step 2. In the `PerformBackupAsync` method of `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a conditional call to `RunIntegrityCheckAsync` after the VACUUM step and before the file copy operations. Insert this logic immediately after the existing VACUUM due-check block:

```csharp
// Run integrity check if enabled in configuration
if (_config.Value.RunIntegrityCheck)
{
    await RunIntegrityCheckAsync(cancellationToken);
}
else
{
    _logger.LogDebug("PRAGMA integrity_check is disabled by configuration.");
}
```

This ensures the integrity check runs only when `RunIntegrityCheck` is `true` in config, and executes after VACUUM (so any structural issues introduced during compaction are caught) but before file copy (so the backup captures a verified state). The integrity check result does not affect whether the backup proceeds — it is purely informational.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build and Verify Compilation

- Step 3. Build the entire solution to confirm that all changes compile without errors:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the integrity check integration is syntactically correct, properly typed, and integrates cleanly with the existing `BackupService` methods including `PerformBackupAsync`, `ExecuteVacuumAsync`, and configuration access via `_config.Value.RunIntegrityCheck`.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm that the private method `RunIntegrityCheckAsync` exists, uses `context.Database.SqlQueryRaw<string>("PRAGMA integrity_check")`, runs within a scoped service provider, and logs results appropriately (Information for `"ok"`, Warning for non-`"ok"` lines).
- Verification Step 2. Confirm that `PerformBackupAsync` includes the conditional integrity check call guarded by `_config.Value.RunIntegrityCheck`, positioned after VACUUM logic and before file copy operations.
- Verification Step 3. Verify that `RunIntegrityCheckAsync` catches exceptions gracefully (non-aborting) so a failed integrity check does not prevent the backup from completing.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 5. Review that the method iterates over query results line-by-line, distinguishing `"ok"` (clean) from any other output (corruption indicators), logging each appropriately.

## Depends On
PH10-T06 (Implement SQLite VACUUM Command — the BackupService class must exist with all core methods including `PerformBackupAsync`, VACUUM execution via `ExecuteVacuumAsync`, and scoped context patterns before integrity check can be integrated into the cycle)

## References
- [Microsoft Learn - SqlQueryRaw](https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.relationaldatabasefacadeextensions.sqlqueryraw?view=efcore-10.0) — Executes raw SQL queries returning scalar or unmapped types; the correct API for `PRAGMA integrity_check` in EF Core .NET 10 (replaces deprecated `SqlQuery`).
- [Microsoft Learn - Executing raw SQL commands with EF Core](https://learn.microsoft.com/ef/core/querying/raw-sql) — Best practices for raw SQL execution including scoped contexts and transaction handling.
- [SQLite Documentation - PRAGMA integrity_check](https://www.sqlite.org/pragma.html#pragma_integrity_check) — Verifies the database for structural errors by examining B-tree index entries, cross-references, and hyperlink structures. Returns `"ok"` on success or detailed error descriptions per issue found.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines integrity check requirements including execution during each backup cycle and warning logging on corruption detection.
- Consideration: `PRAGMA integrity_check` can be slow on large databases (it scans the entire file). The implementation must not block or timeout the backup cycle. If the check throws an exception, the backup proceeds anyway to ensure a recovery point is still captured.
- Evaluation: Using `SqlQueryRaw<string>` over `ExecuteSqlRaw` for integrity_check because PRAGMA returns result rows (not row count), and we need to inspect each line of output to determine if issues were detected. `ExecuteSqlRaw` would discard the results, making it impossible to distinguish a clean database from one with errors.

## Technology
C#, .NET 10, ASP.NET Core Hosted Service, SQLite, Entity Framework Core, Azure Aspire, System.IO
