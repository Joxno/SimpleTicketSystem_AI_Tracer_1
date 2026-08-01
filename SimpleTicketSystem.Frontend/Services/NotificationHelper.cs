using MudBlazor;
using Microsoft.Extensions.Logging;

namespace SimpleTicketSystem.Frontend.Services;

public partial class NotificationHelper
{
    private readonly ISnackbar m_Snackbar;
    private readonly ILogger<NotificationHelper> m_Logger;

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Toast notification (success): {Message}")]
    private static partial void LogSuccess(ILogger logger, string message);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Toast notification (error): {Message}")]
    private static partial void LogError(ILogger logger, string message);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Toast notification (info): {Message}")]
    private static partial void LogInfo(ILogger logger, string message);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Toast notification (warning): {Message}")]
    private static partial void LogWarning(ILogger logger, string message);

    public NotificationHelper(ISnackbar Snackbar, ILogger<NotificationHelper> Logger)
    {
        m_Snackbar = Snackbar;
        m_Logger = Logger;
    }

    public void ShowSuccess(string Message)
    {
        LogSuccess(m_Logger, Message);
        m_Snackbar.Add(Message, Severity.Success);
    }

    public void ShowError(string Message)
    {
        LogError(m_Logger, Message);
        m_Snackbar.Add(Message, Severity.Error);
    }

    public void ShowInfo(string Message)
    {
        LogInfo(m_Logger, Message);
        m_Snackbar.Add(Message, Severity.Info);
    }

    public void ShowWarning(string Message)
    {
        LogWarning(m_Logger, Message);
        m_Snackbar.Add(Message, Severity.Warning);
    }
}
