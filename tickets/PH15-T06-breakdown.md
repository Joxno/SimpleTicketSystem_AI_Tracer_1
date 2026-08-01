# Verify Backup Service Creates Backups

## Ticket ID
PH15-T06

## Ticket Title
End-to-End Verification: Confirm Backup Service Creates Correctly Named and Complete Database Backups

## Description & Scope

Perform a manual end-to-end verification that the `BackupService` (registered as an `IHostedService` in the AppHost) correctly creates timestamped backup copies of the SQLite database file, including associated WAL and SHM auxiliary files when present. This test validates the complete backup lifecycle: timer-triggered execution, file copying logic, cross-platform path handling, rolling retention policy, VACUUM maintenance, and PRAGMA integrity_check — all as implemented in Phase 10 (PH10-T01 through PH10-T08).

**In Scope:**
- Start the full Aspire AppHost application stack with a pre-populated SQLite database
- Trigger a backup cycle either by waiting for the configured interval or by reducing `IntervalMinutes` to 1 minute in appsettings.json for faster testing
- Verify that backup files are created in the configured backup directory (`AppData/Backups` by default)
- Confirm backup directory naming follows the timestamp format (e.g., `2026-07-31_14-30-00`)
- Verify that `.db`, `-wal`, and `-shm` files are all copied when present
- Verify that missing auxiliary files (WAL/SHM) do not cause the backup to fail
- Confirm rolling retention policy deletes oldest backups exceeding the configured `RetentionCount`
- Check structured logs in Aspire Dashboard for backup lifecycle events

**Out of Scope:**
- Modifying or extending the BackupService implementation — this is a verification ticket only
- Automated integration testing — this is manual verification
- Testing backup service under high load or concurrent database access scenarios

## Implementation Steps

### Phase 1: Prepare Test Database with Content

- Step 1. Build the complete solution to ensure all projects compile without errors. Run `dotnet build SimpleTicketSystem.sln` from the solution root and confirm zero compilation errors.
- Relevant Skills: csharp-code-style, setup-dotnet-project

- Step 2. Verify that the AppHost project's `appsettings.json` at `SimpleTicketSystem.AppHost/appsettings.json` contains a `Backup` configuration section (or add one if missing). The Backup config must include keys matching the properties in [`BackupConfig`](SimpleTicketSystem.AppHost/Config/BackupConfig.cs): `Enabled`, `IntervalMinutes`, `RetentionCount`, `BackupDirectory`, `VacuumIntervalDays`, `RunIntegrityCheck`. If the section is absent, add it to enable the backup service for testing.
- Relevant Skills: design-architecture-configuration

- Step 3. Temporarily reduce the backup interval to accelerate testing. In `SimpleTicketSystem.AppHost/appsettings.json`, set `"IntervalMinutes": 1` in the Backup configuration section so a backup fires within one minute of startup. Record the original value for restoration after testing.
- Relevant Skills: design-architecture-configuration

- Step 4. Ensure the SQLite database exists and contains data to back up. Check if `SimpleTicketSystem.Api/AppData/tickets.db` exists. If it does not exist, start the AppHost once briefly (let it run for ~10 seconds then press Ctrl+C) to trigger EF Core migration creation, then stop it. This ensures the database file is created before running the backup test.
- Relevant Skills: setup-dotnet-project

- Step 5. Insert at least one ticket into the database so there is meaningful content to back up. Use a direct SQLite command or call the API endpoint to create a test ticket. For example, use PowerShell with `sqlite3`:
```powershell
sqlite3 "SimpleTicketSystem.Api/AppData/tickets.db" "INSERT INTO Tickets (Name, Description, Status) VALUES ('Backup Test Ticket', 'Created for backup verification', 'Draft');"
```
- Relevant Skills: csharp-code-style

### Phase 2: Start AppHost and Trigger Backup Cycle

- Step 6. Clean any existing backup directories to ensure a fresh test state. Delete the contents of `SimpleTicketSystem.AppHost/bin/Debug/net10.0/AppData/Backups` (or wherever the backup directory resolves relative to `AppContext.BaseDirectory`) using PowerShell:
```powershell
Remove-Item -Recurse -Force -ErrorAction SilentlyContinue "SimpleTicketSystem.AppHost/bin/Debug/net10.0/AppData/Backups/*"
```
- Relevant Skills: design-architecture-configuration

- Step 7. Start the Aspire AppHost from the solution root by running `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`. Monitor console output for startup messages including "BackupService initialized" log entries showing database path and backup directory.
- Relevant Skills: best-practices-dotnet-web-api

- Step 8. Wait for at least one backup cycle to complete (approximately `IntervalMinutes` + a small buffer, e.g., wait ~90 seconds if interval is set to 1 minute). Monitor the console output or Aspire Dashboard logs for "Backup cycle completed" messages from the BackupService.
- Relevant Skills: best-practices-aspnet-core-telemetry

### Phase 3: Verify Backup Files Exist and Are Correctly Named

- Step 9. Navigate to the backup directory (relative to `AppContext.BaseDirectory`, which is `SimpleTicketSystem.AppHost/bin/Debug/net10.0/`). List the contents of the `AppData/Backups` subdirectory using PowerShell:
```powershell
Get-ChildItem -Path "SimpleTicketSystem.AppHost/bin/Debug/net10.0/AppData/Backups" -Recurse | Format-Table FullName, Length
```
Verify that at least one timestamped backup subdirectory exists (e.g., `2026-07-31_14-30-00`).

- Relevant Skills: csharp-code-style

- Step 10. Inside the most recent backup directory, verify the presence of the database file (`tickets.db` or whatever the configured DB filename is). Confirm that the file size matches the source database file approximately (allowing for minor differences due to WAL state at copy time):
```powershell
$SourceDb = "SimpleTicketSystem.Api/AppData/tickets.db"
$BackupDir = Get-ChildItem "SimpleTicketSystem.AppHost/bin/Debug/net10.0/AppData/Backups" | Sort-Object Name -Descending | Select-Object -First 1
$BackupDb = Join-Path $BackupDir.FullName (Split-Path $SourceDb -Leaf)
Write-Host "Source DB size: $((Get-Item $SourceDb).Length) bytes"
Write-Host "Backup DB size: $((Get-Item $BackupDb).Length) bytes"
```

- Relevant Skills: csharp-code-style

### Phase 4: Verify WAL and SHM File Handling

- Step 11. Check for WAL (Write-Ahead Log) file presence in the backup directory. If the source database has an active WAL file (`tickets.db-wal`), verify that it was also copied to the backup directory as `tickets.db-wal`. If no WAL file exists at the source, confirm that the absence does not cause any error or crash — the service should handle this gracefully per PH10-T03 design.
```powershell
$WalSource = "SimpleTicketSystem.Api/AppData/tickets.db-wal"
if (Test-Path $WalSource) {
    Write-Host "WAL file exists at source — checking backup copy..."
    Test-Path (Join-Path $BackupDir.FullName "tickets.db-wal")
} else {
    Write-Host "No WAL file at source — service should have skipped it gracefully."
}
```

- Relevant Skills: csharp-code-style

- Step 12. Repeat the same check for the SHM (Shared Memory) file (`tickets.db-shm`). Verify presence in backup if present at source, or graceful skip if absent.
```powershell
$ShmSource = "SimpleTicketSystem.Api/AppData/tickets.db-shm"
if (Test-Path $ShmSource) {
    Write-Host "SHM file exists at source — checking backup copy..."
    Test-Path (Join-Path $BackupDir.FullName "tickets.db-shm")
} else {
    Write-Host "No SHM file at source — service should have skipped it gracefully."
}
```

- Relevant Skills: csharp-code-style

### Phase 5: Verify Retention Policy

- Step 13. Trigger multiple backup cycles to test the rolling retention policy. With `IntervalMinutes` set to 1 and `RetentionCount` set to a small value (e.g., 2 or 3), wait for enough cycles to exceed the retention limit. After waiting, count the number of backup subdirectories in `AppData/Backups`:
```powershell
$BackupDirs = Get-ChildItem "SimpleTicketSystem.AppHost/bin/Debug/net10.0/AppData/Backups" -Directory
Write-Host "Total backup directories: $($BackupDirs.Count)"
Write-Host "Retention limit configured: (check appsettings.json RetentionCount value)"
```
Verify that the count does not exceed `RetentionCount`, confirming that older backups were deleted automatically.

- Relevant Skills: design-architecture-configuration

### Phase 6: Verify VACUUM and Integrity Check in Logs

- Step 14. Open the Aspire Dashboard (URL shown in AppHost console output, typically `http://localhost:15000`). Navigate to the Logs tab and filter by the AppHost resource. Search for log entries from BackupService including: "Starting SQLite VACUUM maintenance" (EventId 26), "SQLite VACUUM completed successfully" (EventId 27), "Starting SQLite PRAGMA integrity_check" (EventId 30), and "SQLite PRAGMA integrity_check passed" (EventId 31). Confirm these events appear in the log stream, indicating that VACUUM and integrity check ran during backup cycles.
- Relevant Skills: best-practices-aspnet-core-telemetry

### Phase 7: Cleanup and Restore Configuration

- Step 15. Stop the AppHost by pressing Ctrl+C in the terminal. Restore the original `IntervalMinutes` value in `SimpleTicketSystem.AppHost/appsettings.json` to avoid running backups every minute in production or development.
- Relevant Skills: design-architecture-configuration

## Verification

- Verification Step 1. Build verification: Solution builds cleanly with `dotnet build SimpleTicketSystem.sln` — zero compilation errors.
- Verification Step 2. Backup creation: At least one timestamped backup directory exists under `AppData/Backups` after the configured interval elapses; directory name follows `yyyy-MM-dd_HH-mm-ss` format.
- Verification Step 3. File completeness: The database file (`.db`) is present in each backup directory with a size matching the source database approximately.
- Verification Step 4. WAL/SHM handling: Auxiliary files are copied when present at source; their absence does not cause errors or crashes — service handles missing files gracefully.
- Verification Step 5. Retention policy: Number of backup directories does not exceed configured `RetentionCount`; oldest backups beyond the limit are automatically deleted.
- Verification Step 6. VACUUM and integrity check: Structured logs in Aspire Dashboard confirm VACUUM execution (EventId 26/27) and PRAGMA integrity_check execution (EventId 30/31).

## Depends On
PH15-T05 (End-to-End Test: Frontend Full Workflow), PH10-T08 (Register BackupService in AppHost DI)

## References
- [SQLite Online Backup API](https://www.sqlite.org/backup.html) — Reference for SQLite backup mechanisms; the service uses file-level copy rather than the online backup API, which is acceptable for low-concurrency scenarios.
- [SQLite WAL Mode](https://www.sqlite.org/wal.html) — Write-Ahead Logging mode documentation explaining `.db-wal` and `.db-shm` auxiliary files that must be backed up alongside the main database.
- [PeriodicTimer in .NET](https://learn.microsoft.com/en-us/dotnet/api/system.threading.periodictimer) — Used by BackupService for interval-based backup scheduling.
- Consideration: The backup service copies files at the filesystem level, not using SQLite's online backup API. This means there is a brief window where the database may be modified during copy. For this project scale (< 100 users), this risk is acceptable. If stronger consistency guarantees are needed in the future, consider switching to `sqlite3_backup_api`.
- Consideration: The backup directory path is resolved relative to `AppContext.BaseDirectory`, which differs between development (project bin directory) and deployment (publish output). Ensure backup paths are configured appropriately for each environment.
- Evaluation: File-level copy is chosen over SQLite online backup API for simplicity and zero additional dependencies. The WAL mode ensures that the main `.db` file is rarely modified during normal operations, reducing the risk of inconsistent backups.

## Technology
C#, .NET 10, ASP.NET Core, Azure Aspire, SQLite, Entity Framework Core, IHostedService, PeriodicTimer, OpenTelemetry
