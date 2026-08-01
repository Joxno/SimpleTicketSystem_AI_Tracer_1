# Add Blazor WebAssembly API Base URL Configuration

## Ticket ID
PH11-T04

## Ticket Title
Configure Named HttpClient with Aspire-Driven API Base URL in Blazor WebAssembly Frontend

## Description & Scope

Ensure the Blazor WebAssembly frontend correctly resolves and uses the backend API base URL through configuration, supporting both Aspire orchestration (where the URL is injected at runtime) and standalone development (where a static fallback is used). This builds on PH11-T03 (TicketApiClient service) which consumes the named "Api" HttpClient.

The current `Program.cs` already registers a named HttpClient("Api") that reads `builder.Configuration["ApiBaseUrl"]`. However, several issues need to be addressed:
- The fallback value (`"/"`) points to the Blazor host itself, not the backend API — this should fail fast or use a proper development URL.
- The `appsettings.json` contains `"https+http://api"` which is an Aspire service discovery URI that cannot be used directly by HttpClient in Blazor WASM (no resolver).
- The AppHost does not explicitly inject the resolved API endpoint URL into the Frontend's `ApiBaseUrl` environment variable.

**In Scope:**
- Update `Program.cs` to validate ApiBaseUrl is present and fail fast if missing
- Update `wwwroot/appsettings.json` with a proper development fallback URL for standalone runs
- Add `.WithEnvironment("ApiBaseUrl", ...)` in AppHost Program.cs to inject the resolved API endpoint at runtime
- Verify end-to-end that HTTP requests from Blazor WASM target the correct API backend

**Out of Scope:**
- Adding HTTP message handlers (logging, auth) — those are future enhancements
- Implementing typed HttpClient (the named client pattern is sufficient)
- Creating UI pages or consuming the API client (Phase 12+)

## Implementation Steps

### Phase 1: Update Frontend Configuration Files

- Step 1. Update `SimpleTicketSystem.Frontend/wwwroot/appsettings.json` to use a proper development fallback URL instead of the Aspire service discovery URI `"https+http://api"`. Replace with a localhost HTTPS URL that matches the API's default development port:

```json
{
  "ApiBaseUrl": "https://localhost:5001"
}
```

This value serves as the static fallback for standalone `dotnet run` scenarios without Aspire. When running under Aspire, this value will be overridden by the injected environment variable from AppHost. The port `5001` is a conventional choice for local API development; it should match whatever port the API project uses in its launchSettings.json.

- Relevant Skills: best-practices-blazor-wasm-api-backend, design-architecture-configuration

- Step 2. Create `SimpleTicketSystem.Frontend/wwwroot/appsettings.Development.json` to provide an environment-specific override for local development. This ensures that when running without Aspire in the Development environment, the correct API URL is used:

```json
{
  "ApiBaseUrl": "https://localhost:5001"
}
```

Blazor WebAssembly loads configuration from `appsettings.json` first, then overrides with `appsettings.{Environment}.json`. This file ensures that local development always targets the correct API endpoint regardless of how the app is launched.

- Relevant Skills: best-practices-blazor-wasm-api-backend, design-architecture-configuration

### Phase 2: Update Frontend Program.cs for Robust Configuration

- Step 3. Update `SimpleTicketSystem.Frontend/Program.cs` to validate that ApiBaseUrl configuration is present and fail fast if missing. Replace the current fallback (`?? "/"`) with a proper validation that throws an exception when the key is absent:

```csharp
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SimpleTicketSystem.Frontend;

var t_Builder = WebAssemblyHostBuilder.CreateDefault(args);

// Required on .NET 10 for environment variable injection from Aspire gateway
t_Builder.Configuration.AddEnvironmentVariables();

t_Builder.RootComponents.Add<App>("#app");
t_Builder.RootComponents.Add<HeadOutlet>("head::after");

t_Builder.Services.AddHttpClient("Api", client =>
{
    var t_ApiUrl = t_Builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException("ApiBaseUrl configuration is missing.");
    client.BaseAddress = new Uri(t_ApiUrl);
});

await t_Builder.Build().RunAsync();
```

The `??` fallback to `"/"` was incorrect because it pointed HttpClient at the Blazor host itself rather than the backend API. Failing fast with a clear error message is preferred — if configuration is missing, the app should not start silently with broken HTTP calls. The `AddEnvironmentVariables()` call ensures that Aspire-injected environment variables are available to the configuration system.

- Relevant Skills: best-practices-blazor-wasm-api-backend, setup-blazor-wasm-project, csharp-code-style

### Phase 3: Configure AppHost to Inject API Endpoint URL

- Step 4. Update `SimpleTicketSystem.AppHost/Program.cs` to inject the resolved API endpoint URL into the Frontend resource as an environment variable named `ApiBaseUrl`. Add `.WithEnvironment("ApiBaseUrl", t_Api.GetEndpoint("https"))` to the frontend resource definition:

```csharp
var t_Frontend = t_Builder.AddBlazorWasmProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(t_Api)
    .WithEnvironment("ApiBaseUrl", t_Api.GetEndpoint("https"));
```

This bridges the gap between Aspire's service discovery and Blazor WASM. The `t_Api.GetEndpoint("https")` call resolves to the actual HTTPS URL of the API project (e.g., `https://localhost:52847`). This value is injected as an environment variable into the Frontend resource at startup, which overrides the static `appsettings.json` value via .NET's configuration system. The `.WithReference(t_Api)` call ensures proper startup ordering — the API starts before the Frontend.

- Relevant Skills: best-practices-blazor-wasm-api-backend, aspire-getting-started-project-setup

### Phase 4: Verify Configuration Flow

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects, especially `SimpleTicketSystem.Frontend` and `SimpleTicketSystem.AppHost`.

- Relevant Skills: setup-dotnet-project

- Step 6. Start the AppHost and verify that the Frontend receives the correct API base URL. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Check the Aspire Dashboard or console output to confirm:
1. The API project starts with an HTTPS endpoint on a dynamic port
2. The Frontend resource has the `ApiBaseUrl` environment variable set to the resolved API URL (not `"https+http://api"`)
3. No startup errors related to missing configuration

- Relevant Skills: aspire-getting-started-project-setup

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/wwwroot/appsettings.json` — it must contain `"ApiBaseUrl": "https://localhost:5001"` (not the Aspire URI format).

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Program.cs` — the HttpClient registration must use `throw new InvalidOperationException(...)` as the fallback, not `?? "/"`.

- Verification Step 4. Start AppHost with `dotnet run --project SimpleTicketSystem.AppHost` and verify in console output or Aspire Dashboard that the Frontend resource has an environment variable `ApiBaseUrl` pointing to a valid HTTPS URL (e.g., `https://localhost:5xxxx`).

- Verification Step 5. Open the Blazor WASM app in a browser and use developer tools Network tab to confirm that API requests target the correct backend URL (not `/api/tickets` relative to the Blazor host).

## Depends On
PH11-T03 (TicketApiClient service created — this ticket configures the HttpClient it depends on)

## References
- [Call a web API from ASP.NET Core Blazor](https://learn.microsoft.com/aspnet/core/blazor/call-web-api?view=aspnetcore-10.0#named-httpclient-with-ihttpclientfactory) — Official Microsoft docs for named HttpClient with IHttpClientFactory in Blazor WASM
- [Blazor WebAssembly additional security scenarios](https://learn.microsoft.com/aspnet/core/blazor/security/webassembly/additional-scenarios?view=aspnetcore-10.0#attach-tokens-to-outgoing-requests) — Named HttpClient configuration patterns
- Consideration: Blazor WASM does not have Aspire's service discovery resolver, so `https+http://api` URIs in appsettings.json cannot be resolved at runtime — they must be overridden by environment variables injected via `.WithEnvironment()`
- Evaluation: Using `.WithEnvironment("ApiBaseUrl", api.GetEndpoint("https"))` is preferred over relying on the Aspire Blazor Gateway's automatic injection, because it gives explicit control and works regardless of gateway configuration changes

## Technology
C#, .NET 10, Blazor WebAssembly, ASP.NET Core, IHttpClientFactory, Azure Aspire, Configuration System
