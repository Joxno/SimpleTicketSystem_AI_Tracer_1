using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SimpleTicketSystem.Api.Helpers;

/// <summary>Security checks for application startup.</summary>
internal static partial class SecurityCheckHelper
{
    public static void CheckBindingSecurity(IConfiguration Configuration, ILogger Logger)
    {
        var t_Urls = Configuration.GetSection("Urls").GetChildren()
            .Select(K => K.Value!)
            .ToList();

        if (t_Urls.Count == 0)
        {
            return;
        }

        foreach (var t_Url in t_Urls.Where(Url => _IsPublicBinding(Url)))
        {
            LogSecurityWarning(Logger, t_Url);
        }
    }

    private static bool _IsPublicBinding(string Url)
    {
        try
        {
            var t_Uri = new Uri(Url);
            return t_Uri.Host.Equals("0.0.0.0", System.StringComparison.Ordinal) || t_Uri.Host.Equals("*", System.StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message =
        "SECURITY WARNING: Application is bound to potentially public address '{Url}'. " +
        "This system has NO authentication or authorization. All endpoints are publicly accessible. " +
        "Ensure network-level security (firewall, VPC, private network) is in place before exposing this application.")]
    private static partial void LogSecurityWarning(ILogger logger, string url);
}
