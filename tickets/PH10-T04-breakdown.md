# Implement Rolling Retention Policy for Backup Directories

## Ticket ID
PH10-T04

## Ticket Title
Implement Rolling Retention Policy in `BackupService` to Delete Oldest Backups Exceeding Configurable Retention Count

## Description & Scope

Add a rolling retention policy to the existing `BackupService` class that enforces a configurable limit on the number of backup directories retained. After each successful backup cycle (implemented in PH10-T03), the service scans the backup base directory, sorts subdirectories by age, and deletes the oldest ones until only the configured retention count remains (default: 5, from `BackupConfig.RetentionCount`).

The retention policy operates on timestamped subdirectories created by `PerformBackupAsync` (e.g., `AppData/Backups/2026-07-29_143000/`). Each subdirectory represents one backup snapshot. The oldest backups are identified by their directory name (which encodes a UTC timestamp in sortable `yyyy-MM-dd_HHmmss` format), and deleted recursively using `Directory.Delete(path, true)`.

**In Scope:**
- Implement `ApplyRetentionPolicyAsync` private method in `BackupService` that enforces the retention limit
- Read `RetentionCount` from `BackupConfig` via `_config.Value.RetentionCount`
- List all subdirectories under the backup base directory and sort by timestamp name (oldest first)
- Delete oldest backup directories exceeding the retention count
- Call `ApplyRetentionPolicyAsync` at the end of `PerformBackupAsync` after file copy completes
- Add structured logging for each deleted backup directory

**Out of Scope:**
- Cross-platform path handling refinements (PH10-T05) — this ticket assumes Windows-style paths; PH10-T05 will harden cross-platform compatibility
- SQLite VACUUM command (PH10-T06)
- PRAGMA integrity_check (PH10-T07)
- DI registration in Program.cs (PH10-T08)

## Implementation Steps

### Phase 1: Implement ApplyRetentionPolicyAsync Method

- Step 1. Add a new private async method `ApplyRetentionPolicyAsync` to `SimpleTicketSystem.AppHost/Services/BackupService.cs`. Place this method after the existing `CopyFileWithRetryAsync` helper. This method enforces the rolling retention limit by scanning the backup base directory and deleting the oldest subdirectories beyond the configured count:

```csharp
private async Task ApplyRetentionPolicyAsync(CancellationToken cancellationToken)
{
    var retentionCount = _config.Value.RetentionCount;
    var backupBaseDir = _config.Value.BackupDirectory;

    if (!Directory.Exists(backupBaseDir))
    {
        _logger.LogInformation("Backup directory does not exist; skipping retention policy.");
        return;
    }

    var backupDirs = Directory.GetDirectories(backupBaseDir)
        .Select(Path.GetFileName)
        .OrderBy(d => d) // Timestamp format yyyy-MM-dd_HHmmss sorts lexicographically in chronological order
        .ToList();

    var dirsToDelete = backupDirs.Take(Math.Max(0, backupDirs.Count - retentionCount)).ToList();

    foreach (var dirName in dirsToDelete)
    {
        var fullPath = Path.Combine(backupBaseDir, dirName);
        try
        {
            Directory.Delete(fullPath, recursive: true);
            _logger.LogInformation("Deleted old backup directory: {BackupDirectory} (retention limit: {RetentionCount})", dirName, retentionCount);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not delete old backup directory: {BackupDirectory}. File may be in use.", dirName);
        }

        // Yield to allow cancellation check between deletions
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
    }

    if (dirsToDelete.Count > 0)
    {
        _logger.LogInformation("Retention policy applied: removed {Count} backup(s), retained {Retained} of {Total}.", dirsToDelete.Count, backupDirs.Count - dirsToDelete.Count, backupDirs.Count);
    }
    else
    {
        _logger.LogInformation("Retention policy check complete: {Count} backups within limit of {RetentionCount}.", backupDirs.Count, retentionCount);
    }
}
```

This method performs the following steps:
1. Reads `RetentionCount` from config (default: 5)
2. Lists all subdirectories in the backup base directory
3. Extracts directory names and sorts them lexicographically — since timestamps use `yyyy-MM-dd_HHmmss` format, this produces chronological order (oldest first)
4. Calculates how many directories exceed the retention limit using `Take(Count - RetentionCount)`
5. Deletes each excess directory recursively with `Directory.Delete(path, true)`
6. Catches `IOException` for cases where a file inside the backup is locked, logging a warning instead of failing
7. Yields between deletions to allow cancellation token checks

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Integrate Retention Policy into PerformBackupAsync

- Step 2. Update the `PerformBackupAsync` method in `SimpleTicketSystem.AppHost/Services/BackupService.cs`. At the end of the method, after the file copy loop completes and before the final log message, add a call to `ApplyRetentionPolicyAsync`. Modify the last lines of the method as follows:

Replace this line near the end of `PerformBackupAsync`:
```csharp
_logger.LogInformation("Backup cycle completed for timestamp: {Timestamp}", timestamp);
```

With these two lines:
```csharp
// Apply rolling retention policy after backup completes
await ApplyRetentionPolicyAsync(cancellationToken);

_logger.LogInformation("Backup cycle completed for timestamp: {Timestamp}", timestamp);
```

This ensures that the retention policy runs after every successful backup, keeping the number of retained backups within the configured limit. The retention check is placed inside `PerformBackupAsync` (not in the timer loop from PH10-T02) so it runs atomically with each backup cycle and benefits from the existing error handling around `PerformBackupAsync`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build and Verify Compilation

- Step 3. Build the entire solution to confirm that all changes compile without errors:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that `ApplyRetentionPolicyAsync` is syntactically correct, properly typed against `BackupConfig.RetentionCount`, and integrates cleanly with the existing `PerformBackupAsync` method signature.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm it contains a private method `ApplyRetentionPolicyAsync` that reads `RetentionCount` from config, lists backup subdirectories, sorts them chronologically, and deletes the oldest ones exceeding the limit.
- Verification Step 2. Confirm that `PerformBackupAsync` calls `await ApplyRetentionPolicyAsync(cancellationToken)` after the file copy loop completes.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 4. Manually test by creating multiple timestamped backup directories (e.g., `AppData/Backups/2026-07-29_140000`, `AppData/Backups/2026-07-29_143000`, etc.) exceeding the retention count, then call `ApplyRetentionPolicyAsync` directly and verify that only the N most recent directories remain.

## Depends On
PH10-T03 (Implement File Copy Logic for DB + WAL + SHM — the backup directory structure and timestamped subdirectories must exist before retention policy can operate on them)

## References
- [Microsoft Learn - Directory.Delete](https://learn.microsoft.com/dotnet/api/system.io.directory.delete?view=net-10.0) — Deletes a directory recursively; throws `IOException` if files are in use.
- [Microsoft Learn - Directory.GetDirectories](https://learn.microsoft.com/dotnet/api/system.io.directory.getdirectories?view=net-10.0) — Returns subdirectory paths for scanning backup directories.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines rolling window retention with configurable count (default: 5).
- Consideration: Sorting by directory name (timestamp string `yyyy-MM-dd_HHmmss`) is used instead of file creation time because the timestamp format sorts lexicographically in chronological order. This avoids platform differences in how file system metadata is stored and is more reliable than relying on `CreationTime` which may vary across operating systems or be affected by file copy semantics.
- Consideration: The retention policy uses `Math.Max(0, backupDirs.Count - retentionCount)` to handle the edge case where there are fewer backups than the retention limit — in this scenario, zero directories are deleted and no action is taken.
- Evaluation: Using `Directory.Delete(path, recursive: true)` rather than deleting individual files within each directory because it is simpler and more atomic — the entire backup snapshot is removed as a unit, preventing partial deletion states where some files remain orphaned.

## Technology
C#, .NET 10, ASP.NET Core Hosted Service, SQLite, Azure Aspire, System.IO
