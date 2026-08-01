using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleTicketSystem.AppHost.Config;

namespace SimpleTicketSystem.AppHost.Services;

public sealed partial class BackupService : IBackupService, IHostedService, IDisposable
{
    private readonly ILogger<BackupService> m_Logger;
    private readonly IOptions<BackupConfig> m_Config;
    private readonly IServiceProvider m_ServiceProvider;
    private readonly string m_DbFilePath;
    private readonly string m_BackupBaseDir;
    private readonly int m_VacuumIntervalDays;
    private PeriodicTimer? m_Timer;
    private CancellationTokenSource? m_Cts;
    private bool m_Disposed;
    private DateTime m_LastVacuumTime;

    public BackupService(ILogger<BackupService> Logger, IOptions<BackupConfig> Config, IConfiguration Configuration, IServiceProvider ServiceProvider)
    {
        m_Logger = Logger;
        m_Config = Config;
        m_ServiceProvider = ServiceProvider;

        var t_ConnectionString = Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(t_ConnectionString))
        {
            LogNoConnectionStringFound();
            m_DbFilePath = Path.Combine(AppContext.BaseDirectory, "AppData", "tickets.db");
        }
        else
        {
            var t_KeyValuePair = Array.Find(t_ConnectionString.Split(';'), KeyValuePair => KeyValuePair.StartsWith("Data Source=", StringComparison.Ordinal));
            m_DbFilePath = t_KeyValuePair != null ? t_KeyValuePair.Split('=')[1].Trim() : Path.Combine(AppContext.BaseDirectory, "AppData", "tickets.db");
        }

        var t_BackupRelPath = m_Config.Value.BackupDirectory ?? "AppData/Backups";
        m_BackupBaseDir = Path.Combine(AppContext.BaseDirectory, t_BackupRelPath);

        LogDatabasePathExtracted(m_DbFilePath);
        LogBackupServiceInitializedDbPath(m_DbFilePath);
        LogBackupServiceInitializedBackupDir(m_BackupBaseDir);

        var t_DbParentDir = Path.GetDirectoryName(m_DbFilePath);
        if (!string.IsNullOrEmpty(t_DbParentDir) && !Directory.Exists(t_DbParentDir))
        {
            Directory.CreateDirectory(t_DbParentDir);
            LogCreatedDatabaseParentDirectory(t_DbParentDir);
        }

        if (!Directory.Exists(m_BackupBaseDir))
        {
            Directory.CreateDirectory(m_BackupBaseDir);
            LogBackupBaseDirectoryCreated(m_BackupBaseDir);
        }

        m_LastVacuumTime = DateTime.MinValue;
        m_VacuumIntervalDays = m_Config.Value.VacuumIntervalDays;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Starting backup service...")]
    public partial void LogStartingBackupService();

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Backup interval configured: {IntervalMinutes} minutes")]
    public partial void LogBackupIntervalConfigured(int intervalMinutes);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Backup cycle triggered.")]
    public partial void LogBackupCycleTriggered();

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "Backup operation cancelled.", SkipEnabledCheck = true)]
    public partial void LogBackupOperationCancelled(Exception exception);

    [LoggerMessage(EventId = 5, Level = LogLevel.Error, Message = "Error during backup cycle.")]
    public partial void LogErrorDuringBackupCycle(Exception exception);

    [LoggerMessage(EventId = 6, Level = LogLevel.Information, Message = "Backup timer stopped.")]
    public partial void LogBackupTimerStopped();

    [LoggerMessage(EventId = 7, Level = LogLevel.Information, Message = "Stopping backup service...")]
    public partial void LogStoppingBackupService();

    [LoggerMessage(EventId = 8, Level = LogLevel.Warning, Message = "No DefaultConnection connection string found; backup service may not function correctly.")]
    public partial void LogNoConnectionStringFound();

    [LoggerMessage(EventId = 9, Level = LogLevel.Information, Message = "Database path for backups: {DatabasePath}")]
    public partial void LogDatabasePathExtracted(string databasePath);

    [LoggerMessage(EventId = 23, Level = LogLevel.Information, Message = "BackupService initialized. Database path: {DbPath}")]
    public partial void LogBackupServiceInitializedDbPath(string dbPath);

    [LoggerMessage(EventId = 24, Level = LogLevel.Information, Message = "BackupService initialized. Backup directory: {BackupDir}")]
    public partial void LogBackupServiceInitializedBackupDir(string backupDir);

    [LoggerMessage(EventId = 25, Level = LogLevel.Information, Message = "Created database parent directory: {DbParentDir}")]
    public partial void LogCreatedDatabaseParentDirectory(string dbParentDir);

    [LoggerMessage(EventId = 10, Level = LogLevel.Information, Message = "Creating backup in directory: {BackupDirectory}")]
    public partial void LogCreatingBackupDirectory(string backupDirectory);

    [LoggerMessage(EventId = 11, Level = LogLevel.Warning, Message = "Database parent directory does not exist: {DbParentDir}. Skipping backup.")]
    public partial void LogDatabaseParentDirectoryMissing(string dbParentDir);

    [LoggerMessage(EventId = 12, Level = LogLevel.Information, Message = "Created backup base directory: {BackupBaseDir}")]
    public partial void LogBackupBaseDirectoryCreated(string backupBaseDir);

    [LoggerMessage(EventId = 13, Level = LogLevel.Information, Message = "Source file not found, skipping: {SourcePath}")]
    public partial void LogSourceFileNotFound(string sourcePath);

    [LoggerMessage(EventId = 14, Level = LogLevel.Information, Message = "Copied {FileName} to backup directory.")]
    public partial void LogFileCopied(string fileName);

    [LoggerMessage(EventId = 15, Level = LogLevel.Warning, Message = "Could not copy {FileName} due to file sharing violation. Database may be in use.")]
    public partial void LogFileSharingViolation(Exception exception, string fileName);

    [LoggerMessage(EventId = 16, Level = LogLevel.Information, Message = "Backup cycle completed for timestamp: {Timestamp}")]
    public partial void LogBackupCycleCompleted(string timestamp);

    [LoggerMessage(EventId = 17, Level = LogLevel.Warning, Message = "File copy attempt {Attempt} failed for {Source}. Retrying...")]
    public partial void LogFileCopyRetry(int attempt, string source);

    [LoggerMessage(EventId = 18, Level = LogLevel.Information, Message = "Backup directory does not exist; skipping retention policy.")]
    public partial void LogBackupDirectoryMissing();

    [LoggerMessage(EventId = 19, Level = LogLevel.Information, Message = "Deleted old backup directory: {BackupDirectory} (retention limit: {RetentionCount})")]
    public partial void LogOldBackupDeleted(string backupDirectory, int retentionCount);

    [LoggerMessage(EventId = 20, Level = LogLevel.Warning, Message = "Could not delete old backup directory: {BackupDirectory}. File may be in use.")]
    public partial void LogDeleteFailed(Exception exception, string backupDirectory);

    [LoggerMessage(EventId = 21, Level = LogLevel.Information, Message = "Retention policy applied: removed {Count} backup(s), retained {Retained} of {Total}.")]
    public partial void LogRetentionPolicyApplied(int count, int retained, int total);

    [LoggerMessage(EventId = 22, Level = LogLevel.Information, Message = "Retention policy check complete: {Count} backups within limit of {RetentionCount}.")]
    public partial void LogRetentionWithinLimit(int count, int retentionCount);

    [LoggerMessage(EventId = 26, Level = LogLevel.Information, Message = "Starting SQLite VACUUM maintenance...")]
    public partial void LogInfoStartingVacuum();

    [LoggerMessage(EventId = 27, Level = LogLevel.Information, Message = "SQLite VACUUM completed successfully.")]
    public partial void LogInfoVacuumCompleted();

    [LoggerMessage(EventId = 28, Level = LogLevel.Warning, Message = "SQLite VACUUM failed. Backup will continue without VACUUM this cycle.")]
    public partial void LogWarnVacuumFailed(Exception exception);

    [LoggerMessage(EventId = 29, Level = LogLevel.Debug, Message = "VACUUM not due. Last run: {LastVacuumTime}, Interval: {Interval} days.")]
    public partial void LogDebugVacuumNotDue(DateTime lastVacuumTime, int interval);

    [LoggerMessage(EventId = 34, Level = LogLevel.Debug, Message = "PRAGMA integrity_check is disabled by configuration.")]
    public partial void LogDebugIntegrityCheckDisabled();

    [LoggerMessage(EventId = 30, Level = LogLevel.Information, Message = "Starting SQLite PRAGMA integrity_check...")]
    public partial void LogInfoIntegrityCheckStarting();

    [LoggerMessage(EventId = 31, Level = LogLevel.Information, Message = "SQLite PRAGMA integrity_check passed: database is structurally valid.")]
    public partial void LogInfoIntegrityCheckPassed();

    [LoggerMessage(EventId = 32, Level = LogLevel.Warning, Message = "SQLite PRAGMA integrity_check detected issue: {IssueDetails}")]
    public partial void LogWarnIntegrityCheckIssue(string issueDetails);

    [LoggerMessage(EventId = 33, Level = LogLevel.Warning, Message = "SQLite PRAGMA integrity_check failed. Backup will continue without integrity verification this cycle.")]
    public partial void LogWarnIntegrityCheckFailed(Exception exception);

    public async Task StartAsync(CancellationToken CancellationToken)
    {
        LogStartingBackupService();

        var t_IntervalMinutes = m_Config.Value.IntervalMinutes;
        LogBackupIntervalConfigured(t_IntervalMinutes);

        if (t_IntervalMinutes <= 0)
            return;

        m_Cts = new CancellationTokenSource();
        m_Timer = new PeriodicTimer(TimeSpan.FromMinutes(t_IntervalMinutes));

        while (await m_Timer.WaitForNextTickAsync(m_Cts.Token))
        {
            LogBackupCycleTriggered();
            try
            {
                await PerformBackupAsync(m_Cts.Token);
            }
            catch (OperationCanceledException t_Ex)
            {
                LogBackupOperationCancelled(t_Ex);
                break;
            }
            catch (Exception t_Ex)
            {
                LogErrorDuringBackupCycle(t_Ex);
            }
        }

        LogBackupTimerStopped();
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken CancellationToken)
    {
        LogStoppingBackupService();
        m_Cts?.Cancel();
        m_Timer?.Dispose();
        m_Cts?.Dispose();
        return Task.CompletedTask;
    }

    public async Task PerformBackupAsync(CancellationToken CancellationToken = default)
    {
        var t_Timestamp = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        var t_BackupSubDir = Path.Combine(m_BackupBaseDir, t_Timestamp);

        LogCreatingBackupDirectory(t_BackupSubDir);

        var t_DbParentDir = Path.GetDirectoryName(m_DbFilePath);
        if (!string.IsNullOrEmpty(t_DbParentDir) && !Directory.Exists(t_DbParentDir))
        {
            LogDatabaseParentDirectoryMissing(t_DbParentDir);
            return;
        }

        await _CheckAndExecuteVacuumAsync(CancellationToken);

        // Run integrity check if enabled in configuration
        if (m_Config.Value.RunIntegrityCheck)
        {
            await _RunIntegrityCheckAsync(CancellationToken);
        }
        else
        {
            LogDebugIntegrityCheckDisabled();
        }

        Directory.CreateDirectory(t_BackupSubDir);

        await _CopyBackupFilesAsync(t_BackupSubDir, CancellationToken);

        // Apply rolling retention policy after backup completes
        await _ApplyRetentionPolicyAsync(CancellationToken);

        LogBackupCycleCompleted(t_Timestamp);
    }

    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Timer?.Dispose();
        m_Cts?.Dispose();
        m_Disposed = true;
        GC.SuppressFinalize(this);
    }

    private async Task _CopyFileWithRetryAsync(string Source, string Destination, CancellationToken CancellationToken, int MaxRetries = 3)
    {
        for (int t_Attempt = 0; t_Attempt < MaxRetries; t_Attempt++)
        {
            try
            {
                File.Copy(Source, Destination, overwrite: true);
                await Task.Delay(100, CancellationToken);
                return;
            }
            catch (IOException t_Ex) when (t_Ex.HResult == -2147024864 && t_Attempt < MaxRetries - 1)
            {
                LogFileCopyRetry(t_Attempt + 1, Source);
                await Task.Delay(500 * (t_Attempt + 1), CancellationToken);
            }
        }
    }

    private async Task _CopyBackupFilesAsync(string BackupSubDir, CancellationToken CancellationToken)
    {
        var t_DbFileName = Path.GetFileName(m_DbFilePath);
        var t_WalSourcePath = m_DbFilePath + "-wal";
        var t_ShmSourcePath = m_DbFilePath + "-shm";

        var t_FilesToCopy = new (string Source, string Name)[]
        {
            (m_DbFilePath, t_DbFileName),
            (t_WalSourcePath, t_DbFileName + "-wal"),
            (t_ShmSourcePath, t_DbFileName + "-shm")
        };

        foreach (var (t_SourcePath, t_FileName) in t_FilesToCopy)
        {
            var t_DestPath = Path.Combine(BackupSubDir, t_FileName);

            if (!File.Exists(t_SourcePath))
            {
                LogSourceFileNotFound(t_SourcePath);
                continue;
            }

            try
            {
                await _CopyFileWithRetryAsync(t_SourcePath, t_DestPath, CancellationToken);
                LogFileCopied(t_FileName);
            }
            catch (IOException t_Ex) when (t_Ex.HResult == -2147024864)
            {
                LogFileSharingViolation(t_Ex, t_FileName);
            }
        }
    }

    private async Task _ApplyRetentionPolicyAsync(CancellationToken CancellationToken)
    {
        var t_RetentionCount = m_Config.Value.RetentionCount;

        if (!Directory.Exists(m_BackupBaseDir))
        {
            LogBackupDirectoryMissing();
            return;
        }

        var t_BackupDirs = Directory.GetDirectories(m_BackupBaseDir)
            .Select(Path.GetFileName)
            .OrderBy(DirName => DirName, StringComparer.Ordinal)
            .ToList();

        var t_DirsToDelete = t_BackupDirs.Take(Math.Max(0, t_BackupDirs.Count - t_RetentionCount)).ToList();

        foreach (var t_DirName in t_DirsToDelete)
        {
            var t_FullPath = Path.Combine(m_BackupBaseDir, t_DirName ?? string.Empty);
            try
            {
                Directory.Delete(t_FullPath, recursive: true);
                LogOldBackupDeleted(t_DirName ?? string.Empty, t_RetentionCount);
            }
            catch (IOException t_Ex)
            {
                LogDeleteFailed(t_Ex, t_DirName ?? string.Empty);
            }

            await Task.Yield();
            CancellationToken.ThrowIfCancellationRequested();
        }

        if (t_DirsToDelete.Count > 0)
        {
            LogRetentionPolicyApplied(t_DirsToDelete.Count, t_BackupDirs.Count - t_DirsToDelete.Count, t_BackupDirs.Count);
        }
        else
        {
            LogRetentionWithinLimit(t_BackupDirs.Count, t_RetentionCount);
        }
    }

    private async Task _CheckAndExecuteVacuumAsync(CancellationToken CancellationToken)
    {
        var t_TimeSinceLastVacuum = DateTime.UtcNow - m_LastVacuumTime;
        bool t_VacuumDue = m_LastVacuumTime == DateTime.MinValue || t_TimeSinceLastVacuum.TotalDays >= m_VacuumIntervalDays;

        if (t_VacuumDue)
        {
            await _ExecuteVacuumAsync(CancellationToken);
        }
        else
        {
            LogDebugVacuumNotDue(m_LastVacuumTime, m_VacuumIntervalDays);
        }
    }

    private async Task _ExecuteVacuumAsync(CancellationToken CancellationToken)
    {
        LogInfoStartingVacuum();

        try
        {
            using (var t_Connection = new SqliteConnection($"Data Source={m_DbFilePath}"))
            {
                await t_Connection.OpenAsync(CancellationToken);
                using var t_Command = t_Connection.CreateCommand();
                t_Command.CommandText = "VACUUM";
                await t_Command.ExecuteNonQueryAsync(CancellationToken);
            }

            m_LastVacuumTime = DateTime.UtcNow;
            LogInfoVacuumCompleted();
        }
        catch (Exception t_Ex) when (!CancellationToken.IsCancellationRequested)
        {
            LogWarnVacuumFailed(t_Ex);
        }
    }

    private async Task _RunIntegrityCheckAsync(CancellationToken CancellationToken)
    {
        LogInfoIntegrityCheckStarting();

        try
        {
            using var t_Connection = new SqliteConnection($"Data Source={m_DbFilePath}");
            await t_Connection.OpenAsync(CancellationToken);

            using var t_Command = t_Connection.CreateCommand();
            t_Command.CommandText = "PRAGMA integrity_check";
            using var t_Reader = await t_Command.ExecuteReaderAsync(CancellationToken);

            while (await t_Reader.ReadAsync(CancellationToken))
            {
                var t_Line = t_Reader.GetString(0);
                if (t_Line.Trim().Equals("ok", StringComparison.OrdinalIgnoreCase))
                {
                    LogInfoIntegrityCheckPassed();
                }
                else
                {
                    LogWarnIntegrityCheckIssue(t_Line);
                }
            }
        }
        catch (Exception t_Ex) when (!CancellationToken.IsCancellationRequested)
        {
            LogWarnIntegrityCheckFailed(t_Ex);
        }
    }
}
