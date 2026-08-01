# Implement File Copy Logic for DB + WAL + SHM

## Ticket ID
PH10-T03

## Ticket Title
Implement File Copy Logic in `BackupService` to Copy SQLite Database Files (`.db`, `-wal`, `-shm`) to a Timestamped Backup Directory

## Description & Scope

Add the core file copy logic inside the `PerformBackupAsync` method of the existing `BackupService` class. This method is called by the periodic timer established in PH10-T02 on each tick. The implementation copies the SQLite database file (`.db`) and its auxiliary WAL (`-wal`) and SHM (`-shm`) files to a new subdirectory named with a timestamp, ensuring all three components are backed up together for a consistent restore point.

The copy operation must handle cases where the WAL or SHM files do not exist — this is normal when SQLite has already checkpointed the WAL journal or when the database is idle. Missing auxiliary files should be logged as informational messages and must NOT cause the backup to fail.

**In Scope:**
- Implement `PerformBackupAsync` in `BackupService` to copy `.db`, `-wal`, and `-shm` files
- Create a timestamped subdirectory for each backup (e.g., `Backups/2026-07-29_143000/`)
- Read the source database path from configuration or connection string
- Read the backup base directory from `BackupConfig.BackupDirectory`
- Handle missing WAL/SHM files gracefully with informational logging
- Add structured logging for each file copied and any skipped files

**Out of Scope:**
- Rolling retention policy (PH10-T04)
- Cross-platform path handling refinements (PH10-T05)
- SQLite VACUUM command (PH10-T06)
- PRAGMA integrity_check (PH10-T07)
- DI registration in Program.cs (PH10-T08)

## Implementation Steps

### Phase 1: Add Required Using Directives

- Step 1. Add the following using directives at the top of `SimpleTicketSystem.AppHost/Services/BackupService.cs`:

```csharp
using System.IO;
using System.Globalization;
```

The `System.IO` namespace provides `File`, `Directory`, and `Path` classes needed for file operations. The `System.Globalization` namespace is used for invariant culture formatting of timestamps to ensure consistent backup directory naming across operating systems. Verify these usings are not already present before adding them.

- Relevant Skills: csharp-code-style

### Phase 2: Add Private Fields for Backup Path Configuration

- Step 2. In `SimpleTicketSystem.AppHost/Services/BackupService.cs`, add a private readonly field to store the source database path derived from the connection string configuration:

```csharp
private readonly string _databasePath;
```

Place this field alongside the existing `_logger` and `_config` fields. This field will be initialized in the constructor by extracting the `Data Source=` value from the connection string, providing a clean reference to the database file location without repeated parsing.

- Relevant Skills: csharp-code-style

### Phase 3: Extract Database Path in Constructor

- Step 3. Update the constructor of `SimpleTicketSystem.AppHost/Services/BackupService.cs` to extract the database path from the connection string configuration. Add the following logic at the end of the existing constructor body:

```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrEmpty(connectionString))
{
    _logger.LogWarning("No DefaultConnection connection string found; backup service may not function correctly.");
    _databasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData", "tickets.db");
}
else
{
    var keyValuePair = connectionString.Split(';').FirstOrDefault(kvp => kvp.StartsWith("Data Source="));
    _databasePath = keyValuePair != null ? keyValuePair.Split('=')[1].Trim() : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData", "tickets.db");
}

_logger.LogInformation("Database path for backups: {DatabasePath}", _databasePath);
```

This extracts the `Data Source` value from the connection string. If the connection string is missing or malformed, it falls back to a default path (`AppData/tickets.db` relative to the application base directory). The extracted path is logged for debugging purposes.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Implement PerformBackupAsync - Create Timestamped Backup Directory

- Step 4. Replace the placeholder `PerformBackupAsync` method in `SimpleTicketSystem.AppHost/Services/BackupService.cs` with a full implementation that creates a timestamped backup directory and copies all three database files. Update the method as follows:

```csharp
private async Task PerformBackupAsync(CancellationToken cancellationToken)
{
    var timestamp = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
    var backupBaseDir = _config.Value.BackupDirectory;
    var backupSubDir = Path.Combine(backupBaseDir, timestamp);

    _logger.LogInformation("Creating backup in directory: {BackupDirectory}", backupSubDir);

    // Ensure the AppData parent directory exists for the database file
    var dbParentDir = Path.GetDirectoryName(_databasePath);
    if (!string.IsNullOrEmpty(dbParentDir) && !Directory.Exists(dbParentDir))
    {
        _logger.LogWarning("Database parent directory does not exist: {DbParentDir}. Skipping backup.", dbParentDir);
        return;
    }

    // Ensure the backup base directory exists
    if (!Directory.Exists(backupBaseDir))
    {
        Directory.CreateDirectory(backupBaseDir);
        _logger.LogInformation("Created backup base directory: {BackupBaseDir}", backupBaseDir);
    }

    // Create timestamped subdirectory for this backup
    Directory.CreateDirectory(backupSubDir);

    // Define source and destination file paths
    var dbFileName = Path.GetFileName(_databasePath);
    var walSourcePath = _databasePath + "-wal";
    var shmSourcePath = _databasePath + "-shm";

    var filesToCopy = new (string Source, string Name)[]
    {
        (_databasePath, dbFileName),
        (walSourcePath, dbFileName + "-wal"),
        (shmSourcePath, dbFileName + "-shm")
    };

    foreach (var (sourcePath, fileName) in filesToCopy)
    {
        var destPath = Path.Combine(backupSubDir, fileName);

        if (!File.Exists(sourcePath))
        {
            _logger.LogInformation("Source file not found, skipping: {SourcePath}", sourcePath);
            continue;
        }

        try
        {
            // Use copy-with-retry for reliability on locked files
            await CopyFileWithRetryAsync(sourcePath, destPath, cancellationToken);
            _logger.LogInformation("Copied {FileName} to backup directory.", fileName);
        }
        catch (IOException ex) when (ex.HResult == -2147024864) // ERROR_SHARING_VIOLATION
        {
            _logger.LogWarning(ex, "Could not copy {FileName} due to file sharing violation. Database may be in use.", fileName);
        }
    }

    _logger.LogInformation("Backup cycle completed for timestamp: {Timestamp}", timestamp);
}
```

This method performs the following steps:
1. Generates a UTC timestamp string for the backup subdirectory name (e.g., `2026-07-29_143000`)
2. Reads the backup base directory from config (`BackupConfig.BackupDirectory`, default: `AppData/Backups`)
3. Creates the backup base directory if it does not exist
4. Creates a timestamped subdirectory within the backup base directory
5. Iterates over three source files (`.db`, `-wal`, `-shm`), copying each to the backup subdirectory
6. Logs an informational message and skips any file that does not exist (WAL/SHM may be absent)
7. Catches `IOException` with sharing violation HResult for cases where the database is actively in use, logging a warning instead of failing the entire backup

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Implement CopyFileWithRetryAsync Helper Method

- Step 5. Add a private helper method `CopyFileWithRetryAsync` to `SimpleTicketSystem.AppHost/Services/BackupService.cs`. This method wraps `File.Copy` with a simple retry mechanism to handle transient file locking issues common with SQLite WAL mode databases:

```csharp
private async Task CopyFileWithRetryAsync(string source, string destination, CancellationToken cancellationToken, int maxRetries = 3)
{
    for (int attempt = 0; attempt < maxRetries; attempt++)
    {
        try
        {
            File.Copy(source, destination, overwrite: true);
            // Small delay to ensure file handle is released
            await Task.Delay(100, cancellationToken);
            return;
        }
        catch (IOException ex) when (ex.HResult == -2147024864 && attempt < maxRetries - 1)
        {
            _logger.LogWarning("File copy attempt {Attempt} failed for {Source}. Retrying...", attempt + 1, source);
            await Task.Delay(500 * (attempt + 1), cancellationToken); // Increasing delay: 500ms, 1000ms, 1500ms
        }
    }
}
```

This helper retries up to 3 times with increasing delays when a sharing violation occurs. The first retry waits 500ms, the second waits 1000ms. After exhausting retries, the exception propagates to the caller where it is caught and logged as a warning (not a fatal error). This approach balances reliability with simplicity — no need for external retry libraries for this straightforward file copy operation.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 6: Add Using Directive for LINQ Support

- Step 6. Ensure that `System.Linq` is imported at the top of `SimpleTicketSystem.AppHost/Services/BackupService.cs`. This is required by the `FirstOrDefault` call in the constructor (Step 3) and the collection operations in `PerformBackupAsync`:

```csharp
using System.Linq;
```

Verify this using directive is not already present before adding it.

- Relevant Skills: csharp-code-style

### Phase 7: Build Solution to Confirm Compilation

- Step 7. Build the entire solution to verify that all changes compile correctly:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the file copy logic, helper methods, and constructor changes are syntactically correct and type-compatible with the existing `BackupService` class structure established in PH10-T01 and PH10-T02.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm it contains a `_databasePath` field initialized in the constructor by parsing the `DefaultConnection` connection string for `Data Source=`.
- Verification Step 2. Confirm that `PerformBackupAsync` creates a timestamped subdirectory under the configured backup directory, then iterates over `.db`, `-wal`, and `-shm` source files, copying each to the backup subdirectory with graceful handling of missing files.
- Verification Step 3. Confirm that `CopyFileWithRetryAsync` exists as a private helper method with retry logic (max 3 attempts) for sharing violations.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 5. Manually test by creating the `AppData/tickets.db` file, then calling `PerformBackupAsync` directly (e.g., from a temporary test in Program.cs or via debugging) and verify that a timestamped directory is created under `AppData/Backups/` containing a copy of `tickets.db`.

## Depends On
PH10-T02 (Implement Periodic Backup Timer — the timer loop calls `PerformBackupAsync`, which this ticket implements. The service structure from PH10-T01 must also exist.)

## References
- [Microsoft Learn - File.Copy Method](https://learn.microsoft.com/dotnet/api/system.io.file.copy?view=net-10.0) — Documentation for synchronous file copy with overwrite support.
- [Microsoft Learn - Directory.CreateDirectory](https://learn.microsoft.com/dotnet/api/system.io.directory.createdirectory?view=net-10.0) — Creates directories as needed; safe to call on existing directories (no-op).
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines that WAL and SHM files MUST be backed up alongside the main DB file to prevent corruption during restore.
- Consideration: SQLite in WAL mode holds an active lock on the `-wal` file while transactions are in progress. The retry mechanism with increasing delays helps avoid sharing violations, but if the database is under heavy write load, some auxiliary files may still fail to copy. This is acceptable — the main `.db` file is always copied, and the next backup cycle will retry the auxiliary files.
- Evaluation: Using `File.Copy` (synchronous) rather than an async streaming approach because SQLite database files are typically small (< 100MB for this system's use case), making synchronous copy fast enough not to block the timer loop significantly. The brief `Task.Delay(100)` after each copy ensures file handles are released before proceeding.

## Technology
C#, .NET 10, System.IO.File, SQLite WAL Mode, ASP.NET Core IHostedService, Azure Aspire, Microsoft.Extensions.Configuration, OpenTelemetry Logging
