namespace SimpleTicketSystem.AppHost.Config;

public class BackupConfig
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; }
    public int RetentionCount { get; set; }
    public string? BackupDirectory { get; set; }
    public int VacuumIntervalDays { get; set; }
    public bool RunIntegrityCheck { get; set; }
}
