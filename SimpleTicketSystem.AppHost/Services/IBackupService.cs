namespace SimpleTicketSystem.AppHost.Services;

public interface IBackupService
{
    Task PerformBackupAsync(CancellationToken CancellationToken = default);
}
