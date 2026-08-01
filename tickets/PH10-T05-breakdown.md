# Implement Cross-Platform Path Handling in BackupService

## Ticket ID
PH10-T05

## Ticket Title
Implement Cross-Platform Path Handling in `BackupService` for Windows/Linux/macOS Compatibility

## Description & Scope

Audit and update all file system path operations within the existing `BackupService` class (created across PH10-T01 through PH10-T04) to ensure cross-platform compatibility. The service currently uses path construction that may assume Windows-style conventions (e.g., hardcoded backslash separators, drive-letter assumptions). This ticket replaces those with platform-agnostic approaches using `Path.Combine()`, `Path.DirectorySeparatorChar`, and related APIs from `System.IO.Path`.

The goal is to ensure the backup service functions correctly regardless of whether it runs on Windows (backslash separators, drive letters), Linux (forward slash, no drive letters), or macOS (forward slash, case-sensitive paths). All path construction — including database file location, WAL/SHM auxiliary files, and backup directory paths — must be built using `Path.Combine()` rather than string concatenation with hardcoded separators.

**In Scope:**
- Audit all path construction in `BackupService.cs` for platform-specific assumptions
- Replace hardcoded backslash (`\\`) or forward slash (`/`) separators with `Path.Combine()` calls
- Use `Path.DirectorySeparatorChar` where a separator character is needed directly (e.g., logging, string manipulation)
- Ensure auxiliary file names (`.db-wal`, `.db-shm`) are appended using `Path.ChangeExtension()` or safe string concatenation that does not introduce separators
- Resolve the backup base directory relative to the application base path (`AppContext.BaseDirectory` or `IHostEnvironment.ContentRootPath`) rather than assuming a fixed drive letter
- Add structured logging for the resolved database and backup paths at startup for debugging

**Out of Scope:**
- SQLite VACUUM command implementation (PH10-T06)
- PRAGMA integrity_check implementation (PH10-T07)
- DI registration in Program.cs (PH10-T08)
- Logic changes to the backup timer, file copy, or retention policy — only path construction is affected

## Implementation Steps

### Phase 1: Audit Existing Path Operations in BackupService

- Step 1. Read `SimpleTicketSystem.AppHost/Services/BackupService.cs` and identify all locations where file paths are constructed. Look for:
  - String literals containing backslash (`\\`) or forward slash (`/`) as path separators (e.g., `"AppData\\Backups"`, `"C:\\..."`)
  - String concatenation using `+` to build paths (e.g., `basePath + "/Backups/"`)
  - Hardcoded drive letters (e.g., `"C:"`)
  - Direct use of `"/"` or `"\\ "` in path-building expressions

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Replace Path Construction with Cross-Platform APIs

- Step 2. Update the database file path resolution in `SimpleTicketSystem.AppHost/Services/BackupService.cs`. Replace any hardcoded or concatenated database path with `Path.Combine()` using the application base directory. Add a private field `_dbFilePath` that is initialized in the constructor:

```csharp
private readonly string _dbFilePath;

// In constructor, after reading config:
var dbPath = _config.Value.DatabasePath; // e.g., "AppData/tickets.db" or "AppData\\tickets.db"
_dbFilePath = Path.Combine(AppContext.BaseDirectory, dbPath);
```

This ensures the database file path is resolved correctly regardless of the operating system. `Path.Combine()` handles separator normalization automatically — it accepts mixed separators and produces platform-correct output.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. Update the backup directory path resolution in `SimpleTicketSystem.AppHost/Services/BackupService.cs`. Replace any hardcoded backup base directory with a cross-platform construction using `Path.Combine()`. Add a private field `_backupBaseDir` initialized in the constructor:

```csharp
private readonly string _backupBaseDir;

// In constructor, after reading config:
var backupRelPath = _config.Value.BackupDirectory; // e.g., "AppData/Backups"
_backupBaseDir = Path.Combine(AppContext.BaseDirectory, backupRelPath);
```

Update all references to the backup directory within `PerformBackupAsync`, `CopyFileWithRetryAsync`, and `ApplyRetentionPolicyAsync` to use `_backupBaseDir` instead of constructing paths inline. This centralizes path resolution and ensures consistency across all methods.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. Update auxiliary file name construction (WAL and SHM files) in `SimpleTicketSystem.AppHost/Services/BackupService.cs`. Replace any string concatenation that appends `-wal` or `-shm` suffixes with safe approaches that do not introduce path separators:

```csharp
// Instead of: dbPath + "-wal"  (which could produce "tickets.db-wal")
var walPath = _dbFilePath + "-wal"; // Safe: no separator introduced, just string append
var shmPath = _dbFilePath + "-shm"; // Same pattern for SHM file

// Or more explicitly using Path.GetFileNameWithoutExtension:
var dbBaseName = Path.GetFileNameWithoutExtension(_dbFilePath);
var walPath = $"{dbBaseName}-wal";
var shmPath = $"{dbBaseName}-shm";
```

The key constraint is that WAL/SHM suffixes are appended to the filename, not treated as path segments. Using simple string concatenation (without separators) is safe here since no directory separator is introduced. Avoid `Path.Combine()` for this case — it would incorrectly treat `-wal` as a new directory segment.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 5. Update the timestamped backup subdirectory path construction in `SimpleTicketSystem.AppHost/Services/BackupService.cs`. In the `PerformBackupAsync` method, replace any hardcoded separator when creating the per-backup subdirectory with `Path.Combine()`:

```csharp
// Instead of: $"{_backupBaseDir}/2026-07-29_143000" or string concatenation with "/"
var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd_HHmmss");
var backupSubDir = Path.Combine(_backupBaseDir, timestamp);
```

Update all subsequent references to the backup subdirectory (e.g., when copying files into it) to use `backupSubDir` constructed via `Path.Combine()`. This ensures the subdirectory path uses the correct separator for the target platform.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Add Path Resolution Logging and Directory Creation

- Step 6. Add startup logging in the `BackupService` constructor to record the resolved database and backup paths. This aids debugging when the service runs on different platforms or deployment targets:

```csharp
_logger.LogInformation("BackupService initialized. Database path: {DbPath}", _dbFilePath);
_logger.LogInformation("BackupService initialized. Backup directory: {BackupDir}", _backupBaseDir);
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 7. Ensure that the database parent directory and backup base directory are created on demand using `Directory.CreateDirectory()`. In the constructor or at the start of `PerformBackupAsync`, add:

```csharp
// Ensure database parent directory exists
var dbParentDir = Path.GetDirectoryName(_dbFilePath);
if (!string.IsNullOrEmpty(dbParentDir) && !Directory.Exists(dbParentDir))
{
    Directory.CreateDirectory(dbParentDir);
    _logger.LogInformation("Created database parent directory: {DbParentDir}", dbParentDir);
}

// Ensure backup base directory exists
if (!Directory.Exists(_backupBaseDir))
{
    Directory.CreateDirectory(_backupBaseDir);
    _logger.LogInformation("Created backup directory: {BackupDir}", _backupBaseDir);
}
```

This ensures the service can start cleanly on a fresh deployment without pre-existing directories, regardless of platform. `Directory.CreateDirectory()` is idempotent and cross-platform safe.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build and Verify Compilation

- Step 8. Build the entire solution to confirm that all changes compile without errors:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the path refactoring is syntactically correct, properly typed, and integrates cleanly with the existing `BackupService` methods (`PerformBackupAsync`, `CopyFileWithRetryAsync`, `ApplyRetentionPolicyAsync`).

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm that no string literals contain hardcoded path separators (`\\` or `/`) used for path construction. All paths must be built using `Path.Combine()`.
- Verification Step 2. Confirm that the constructor initializes `_dbFilePath` and `_backupBaseDir` fields using `Path.Combine(AppContext.BaseDirectory, ...)` and logs these resolved paths at startup.
- Verification Step 3. Verify that WAL/SHM auxiliary file names are constructed without introducing path separators (simple string append is acceptable; `Path.Combine()` must NOT be used for suffixes like `-wal`).
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 5. Review the code for any remaining use of `"/"` or `"\\ "` in string interpolation or concatenation within path-building expressions. If found, replace with `Path.Combine()`.

## Depends On
PH10-T04 (Implement Rolling Retention Policy — the BackupService class must exist with all core methods including `PerformBackupAsync`, `CopyFileWithRetryAsync`, and `ApplyRetentionPolicyAsync` before cross-platform path hardening can be applied)

## References
- [Microsoft Learn - Path.Combine](https://learn.microsoft.com/dotnet/api/system.io.path.combine?view=net-10.0) — Combines path strings using the platform-appropriate separator; handles mixed separators gracefully.
- [Microsoft Learn - Path.DirectorySeparatorChar](https://learn.microsoft.com/dotnet/api/system.io.path.directoryseparatorchar?view=net-10.0) — Returns `\` on Windows and `/` on Unix platforms. Use when a raw separator character is needed.
- [Microsoft Learn - AppContext.BaseDirectory](https://learn.microsoft.com/dotnet/api/system.appcontext.basedirectory?view=net-10.0) — Returns the base directory of the application, suitable for resolving relative paths to absolute locations.
- [System Design Specification - Section 8.3: Cross-Platform Path Handling](system_design_specification.md#cross-platform-path-handling) — Defines requirements for Windows/Linux/macOS path compatibility in the backup service.
- Consideration: `Path.Combine()` should NOT be used to append WAL/SHM suffixes (e.g., `-wal`, `-shm`) because it treats the suffix as a new directory segment, producing paths like `"AppData/tickets.db/-wal"` instead of `"AppData/tickets.db-wal"`. Simple string concatenation is correct here since no separator is introduced.
- Consideration: `Path.GetInvalidPathChars()` can be used to validate user-provided or config-sourced path segments if the backup directory path becomes configurable via external input, preventing path traversal attacks. For now, paths are hardcoded in config and not user-editable at runtime.
- Evaluation: Using `AppContext.BaseDirectory` rather than `Environment.CurrentDirectory` because the latter can change during execution (e.g., if a subprocess changes directory). `AppContext.BaseDirectory` is stable for the lifetime of the application and reflects the actual location of the executable.

## Technology
C#, .NET 10, ASP.NET Core Hosted Service, SQLite, Azure Aspire, System.IO, Cross-Platform Development
