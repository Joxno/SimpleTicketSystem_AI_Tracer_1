# Add Runtime Security Warning in Program.cs

## Ticket ID
PH15-T01

## Ticket Title
Add Startup Security Warning for Public Binding Addresses in API Program.cs

## Description & Scope

Add a runtime security check at application startup that inspects the configured HTTP binding addresses and logs a prominent warning when the API is bound to publicly accessible interfaces (e.g., `0.0.0.0` or `*`). This serves as an operational safeguard since the system has no authentication layer, meaning any public-facing exposure would leave all endpoints completely unprotected. The check runs once during startup in `SimpleTicketSystem.Api/Program.cs`, inspecting the URLs configured via `Urls__X` configuration keys or the `--urls` launch setting.

**In Scope:**
- Create a helper method `CheckBindingSecurity()` that evaluates configured binding addresses for public exposure indicators
- Integrate the check into `SimpleTicketSystem.Api/Program.cs` early in the startup pipeline (after `WebApplication.CreateBuilder(args)`, before middleware registration)
- Log a clear, prominent warning message using `ILogger.LogWarning` when public binding is detected
- The warning must include the specific binding address that triggered it and explain the security risk (no authentication)
- No blocking behavior — this is advisory only; the application continues to start regardless

**Out of Scope:**
- Blocking startup or refusing to run on public addresses
- Adding authentication or authorization layers
- Firewall configuration or network-level security changes
- UI warnings in the Blazor frontend (this is server-side only)

## Implementation Steps

### Phase 1: Create Security Check Helper Method

- Step 1. Create a new file at `SimpleTicketSystem.Api/Helpers/SecurityCheckHelper.cs`. Define a static helper class with a method that inspects the configured URLs for public binding indicators. Add the namespace and using directives required for configuration access and logging.

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SimpleTicketSystem.Api.Helpers;

/// <summary>
/// Provides security-related checks at application startup time.
/// </summary>
internal static class SecurityCheckHelper
{
    /// <summary>
    /// Checks whether the configured binding addresses suggest public exposure and logs a warning if detected.
    /// </summary>
    /// <param name="configuration">Application configuration containing URL bindings.</param>
    /// <param name="logger">Logger instance for emitting warnings.</param>
    public static void CheckBindingSecurity(IConfiguration configuration, ILogger logger)
    {
        var urls = configuration.GetSection("Urls").GetChildren()
            .Select(k => k.Value)
            .ToList();

        if (urls.Count == 0)
        {
            return;
        }

        foreach (var url in urls)
        {
            if (IsPublicBinding(url))
            {
                logger.LogWarning(
                    "SECURITY WARNING: Application is bound to potentially public address '{Url}'. " +
                    "This system has NO authentication or authorization. All endpoints are publicly accessible. " +
                    "Ensure network-level security (firewall, VPC, private network) is in place before exposing this application.",
                    url);
            }
        }
    }

    private static bool IsPublicBinding(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Host == "0.0.0.0" || uri.Host == "*";
        }
        catch
        {
            // If URL parsing fails, skip this entry — it may be a non-standard format
            return false;
        }
    }
}
```

The helper method `CheckBindingSecurity` reads the `Urls` configuration section (populated by ASP.NET Core from `--urls`, `ASPNET_URLS`, or launchSettings.json). For each URL, it parses the host and checks against known public-binding patterns (`0.0.0.0` meaning all interfaces, and `*` as a wildcard). When a match is found, a detailed warning is logged explaining the security risk.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Integrate Security Check into Program.cs Startup Pipeline

- Step 2. Open `SimpleTicketSystem.Api/Program.cs`. After the line `var t_Builder = WebApplication.CreateBuilder(args);` and before any service registration calls (i.e., before `t_Builder.AddServiceDefaults()`), insert the security check invocation. This ensures the warning fires as early as possible during startup, before any endpoints are configured or listening.

Add these lines immediately after the builder creation:

```csharp
// Security check: warn if bound to public addresses (no auth in this system)
var t_SecurityLogger = t_Builder.Services
    .Build()
    .GetService<ILogger<Program>>();

if (t_SecurityLogger != null)
{
    SecurityCheckHelper.CheckBindingSecurity(t_Builder.Configuration, t_SecurityLogger);
}
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, troubleshooting-aspnetcore

- Step 3. Add the `using` directive for the new helper namespace at the top of `SimpleTicketSystem.Api/Program.cs`. Insert this line alongside the existing using directives near the top of the file (after existing `using` statements):

```csharp
using SimpleTicketSystem.Api.Helpers;
```

- Relevant Skills: csharp-code-style

### Phase 3: Verify Configuration Key Compatibility

- Step 4. Verify that ASP.NET Core populates the `Urls` configuration section correctly. The `Urls` key is set by the generic host based on launchSettings.json profiles, environment variables (`ASPNET_URLS`), or command-line arguments (`--urls`). No additional configuration changes are required — this relies on built-in ASP.NET Core behavior. Confirm that the existing `Properties/launchSettings.json` in the Api project uses standard URL formats like `http://localhost:5000` (which should NOT trigger a warning) and test with `http://0.0.0.0:5000` (which SHOULD trigger a warning).

- Relevant Skills: design-architecture-configuration, troubleshooting-aspnetcore

## Verification

- Verification Step 1. **Build verification:** Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the solution root and confirm zero compilation errors. The new helper class must compile cleanly with no warnings.

- Verification Step 2. **Runtime verification (local binding — no warning):** Start the API with default launch settings (`http://localhost:5000`) by running `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`. Confirm that NO security warning appears in the console output or structured logs, since `localhost` is not a public binding address.

- Verification Step 3. **Runtime verification (public binding — warning fires):** Start the API bound to all interfaces by running `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj --urls http://0.0.0.0:5000`. Confirm that a prominent `WARN` level log message appears containing "SECURITY WARNING", the binding address `http://0.0.0.0:5000`, and the explanation about missing authentication.

- Verification Step 4. **Runtime verification (wildcard binding — warning fires):** Start the API with wildcard binding by running `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj --urls http://*:5000`. Confirm that a similar security warning is logged for the `*` host address.

- Verification Step 5. **Non-blocking behavior verification:** After the warning fires (in steps 3 or 4), confirm that the application continues to start normally and endpoints are accessible — the check must be advisory only, not blocking.

## Depends On
PH14-T05 (Add Loading States for Async Operations) — this ticket is part of Phase 15 final integration work and follows the completion of frontend polish.

## References
- [ASP.NET Core Generic Host Configuration](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/) - Understanding how `Urls` configuration key is populated from launchSettings, environment variables, and command-line args.
- [ASP.NET Core URL Configuration](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-linux-) - Documentation on binding addresses including `0.0.0.0`, `*`, and `localhost` semantics.
- Consideration: The security check is intentionally non-blocking since the system design explicitly allows public endpoints (no auth). The warning is purely advisory to alert operators during development or deployment that they may be exposing unprotected endpoints.
- Consideration: URL parsing via `new Uri(url)` may fail for non-standard formats (e.g., `http://+server`). The helper gracefully handles parse failures by returning `false`, skipping the entry without crashing startup.
- Evaluation: Alternative approaches considered include inspecting `IHostEnvironment` server addresses post-build, but reading from configuration pre-build is simpler and fires earlier in the pipeline before any network sockets are opened.

## Technology
C#, .NET 10, ASP.NET Core, ILogger, IConfiguration, Program.cs startup pipeline
