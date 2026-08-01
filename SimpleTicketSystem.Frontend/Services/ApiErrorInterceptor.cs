using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// HTTP message handler that intercepts failed API responses, parses ProblemDetails,
/// and displays a toast notification via NotificationHelper.
/// </summary>
public sealed partial class ApiErrorInterceptor : DelegatingHandler
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "API Error: {Method} {Uri} -> {StatusCode} - {Title}: {Detail}")]
    private static partial void LogApiError(ILogger logger, string method, string uri, int statusCode, string title, string detail);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "API Request Exception: {Method} {Uri}")]
    private static partial void LogRequestException(ILogger logger, string method, string uri);

    /// <summary>
    /// Lightweight representation of RFC 7807 ProblemDetails for display purposes.
    /// </summary>
    readonly record struct ProblemDetailsMessage(string Title, string Detail);

    private static async Task<ProblemDetailsMessage> _ParseProblemDetailsAsync(HttpResponseMessage Response)
    {
        try
        {
            var t_Body = await Response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(t_Body))
                return new ProblemDetailsMessage("Request Failed", $"Server returned {(int)Response.StatusCode} with no details.");

            using var t_Doc = JsonDocument.Parse(t_Body);
            var t_Root = t_Doc.RootElement;

            var t_Title = t_Root.TryGetProperty("title", out var t_TitleEl)
                ? t_TitleEl.GetString() ?? "Request Failed"
                : "Request Failed";

            var t_Detail = t_Root.TryGetProperty("detail", out var t_DetailEl)
                ? t_DetailEl.GetString() ?? string.Empty
                : string.Empty;

            return new ProblemDetailsMessage(t_Title, t_Detail);
        }
        catch (JsonException)
        {
            // Response body is not valid JSON — fall back to status code message
            return new ProblemDetailsMessage("Request Failed", $"HTTP {(int)Response.StatusCode} - could not parse error details.");
        }
    }

    private readonly ILogger<ApiErrorInterceptor> m_Logger;
    private readonly IServiceProvider m_ServiceProvider;

    public ApiErrorInterceptor(ILogger<ApiErrorInterceptor> Logger, IServiceProvider ServiceProvider)
    {
        m_Logger = Logger;
        m_ServiceProvider = ServiceProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage Request, CancellationToken CancellationToken)
    {
        try
        {
            var t_Response = await base.SendAsync(Request, CancellationToken);

            if (!t_Response.IsSuccessStatusCode)
            {
                await _HandleErrorResponseAsync(t_Response, Request);
            }

            return t_Response;
        }
        catch (Exception t_Ex) when (t_Ex is not OperationCanceledException)
        {
            LogRequestException(m_Logger, Request.Method.Method, Request.RequestUri?.AbsolutePath ?? string.Empty);

            // Show network error toast for user-facing failures
            if (t_Ex is HttpRequestException || t_Ex is TaskCanceledException)
            {
                using var t_Scope = m_ServiceProvider.CreateScope();
                var t_Notification = t_Scope.ServiceProvider.GetRequiredService<NotificationHelper>();
                t_Notification.ShowError($"Network error: {t_Ex.Message}");
            }

            throw; // Re-throw to preserve exception propagation
        }
    }

    private async Task _HandleErrorResponseAsync(HttpResponseMessage Response, HttpRequestMessage Request)
    {
        var t_Message = await _ParseProblemDetailsAsync(Response);

        LogApiError(
            m_Logger,
            Request.Method.Method,
            Request.RequestUri?.AbsolutePath ?? string.Empty,
            (int)Response.StatusCode,
            t_Message.Title ?? "Unknown Error",
            t_Message.Detail ?? string.Empty);

        // Resolve NotificationHelper from the current scope and show toast
        using var t_Scope = m_ServiceProvider.CreateScope();
        var t_Notification = t_Scope.ServiceProvider.GetRequiredService<NotificationHelper>();

        t_Notification.ShowError($"{t_Message.Title}: {t_Message.Detail}");
    }
}
