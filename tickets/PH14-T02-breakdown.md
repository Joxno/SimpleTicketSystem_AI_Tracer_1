# Implement HTTP Error Interceptor in TicketApiClient

## Ticket ID
PH14-T02

## Ticket Title
Implement HTTP Error Interceptor in TicketApiClient to Catch Failed Responses, Parse ProblemDetails, and Display Toast Notifications

## Description & Scope

Add an HTTP error interceptor (`ApiErrorInterceptor`) as a `DelegatingHandler` that wraps all outgoing API requests from the Blazor WebAssembly frontend. When the backend returns a non-success response (4xx/5xx), the interceptor reads the response body, parses RFC 7807 ProblemDetails JSON, extracts the error title and detail fields, and displays a user-friendly toast notification via `NotificationHelper`. This ensures that every API failure — regardless of which page or method triggered it — produces a consistent, informative toast message without requiring try-catch blocks in individual UI components.

This ticket builds on PH14-T01 (MudBlazor Snackbar / NotificationHelper) and modifies the existing `TicketApiClient` infrastructure established in PH11-T03 by adding the interceptor to the HttpClient pipeline via `AddHttpMessageHandler`.

**In Scope:**
- Create `ApiErrorInterceptor` class extending `DelegatingHandler` that intercepts failed HTTP responses
- Parse ProblemDetails JSON from response body (extracting `title`, `detail`, `status` fields)
- Display error toast via `NotificationHelper` with severity mapped to HTTP status code category
- Register the interceptor in `Program.cs` using `.AddHttpMessageHandler<ApiErrorInterceptor>()` on the "Api" named HttpClient
- Handle edge cases: non-JSON error responses, network exceptions (timeout, DNS failure), and empty response bodies

**Out of Scope:**
- Modifying individual TicketApiClient methods to add try-catch blocks — the interceptor handles errors at a lower level
- Authentication token refresh logic (no auth in this project per SDS)
- Retry logic for transient failures
- Global error boundary component (PH14-T03)

## Implementation Steps

### Phase 1: Create ApiErrorInterceptor DelegatingHandler Class

- Step 1. Create the file `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`. Define a class extending `DelegatingHandler` that overrides `SendAsync` to intercept failed responses. Add the using directives for MudBlazor, System.Net.Http, and System.Text.Json at the top:

```csharp
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MudBlazor;

namespace SimpleTicketSystem.Frontend.Services;
```

The `DelegatingHandler` base class provides the `SendAsync(HttpRequestMessage, CancellationToken)` method that every outgoing HTTP request passes through. By overriding this, we can inspect and react to responses before they reach the calling code. The handler runs for all requests made via the "Api" named HttpClient — which is exactly what TicketApiClient uses internally.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 2. Add the class declaration with constructor and field declarations in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`:

```csharp
/// <summary>
/// HTTP message handler that intercepts failed API responses, parses ProblemDetails,
/// and displays a toast notification via NotificationHelper.
/// </summary>
public sealed class ApiErrorInterceptor : DelegatingHandler
{
    private readonly ILogger<ApiErrorInterceptor> _logger;

    public ApiErrorInterceptor(ILogger<ApiErrorInterceptor> logger)
    {
        _logger = logger;
    }

    // SendAsync override implemented in next step...
}
```

The handler depends on `ILogger` for structured logging of error details to the Aspire Dashboard. Note: `NotificationHelper` is a scoped service and cannot be injected directly into the handler constructor because DelegatingHandlers run in their own isolated DI scope (separate from application request scopes). Instead, we will resolve it at interception time using `IServiceProvider` — see Step 4 for the workaround pattern.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend, troubleshooting-blazor-wasm

- Step 3. Add an additional constructor overload that accepts `IServiceProvider` so we can resolve scoped services at request time. Insert this after the existing constructor in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`:

```csharp
private readonly IServiceProvider _serviceProvider;

public ApiErrorInterceptor(ILogger<ApiErrorInterceptor> logger, IServiceProvider serviceProvider)
{
    _logger = logger;
    _serviceProvider = serviceProvider;
}
```

This constructor enables resolving `NotificationHelper` (a scoped service) within the handler's isolated DI scope. The `IServiceProvider` is captured at construction time and used to create a child scope for each intercepted request, ensuring we get the correct scoped instance of `NotificationHelper`. This pattern is documented in Microsoft's HttpClientFactory guidance for scope-aware message handlers.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend, troubleshooting-blazor-wasm

### Phase 2: Implement SendAsync Override with ProblemDetails Parsing

- Step 4. Implement the `SendAsync` override in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`. Add this method after the constructor block:

```csharp
protected override async Task<HttpResponseMessage> SendAsync(
    HttpRequestMessage request, CancellationToken cancellationToken)
{
    var t_Response = await base.SendAsync(request, cancellationToken);

    if (!t_Response.IsSuccessStatusCode)
    {
        await HandleErrorResponseAsync(t_Response, request);
    }

    return t_Response;
}
```

The override calls `base.SendAsync()` to forward the request down the handler chain. On a non-success response (4xx/5xx), it delegates to `HandleErrorResponseAsync` for parsing and toast display. The original response is always returned — we do not swallow or modify it, allowing the calling code (TicketApiClient methods) to still receive the response and throw via `EnsureSuccessStatusCode()` as normal. This ensures the interceptor adds error visibility without changing existing error propagation behavior.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 5. Implement the `HandleErrorResponseAsync` private method in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`. Add this after `SendAsync`:

```csharp
private async Task HandleErrorResponseAsync(HttpResponseMessage response, HttpRequestMessage request)
{
    var t_Message = await ParseProblemDetailsAsync(response);

    // Log error details for telemetry visibility in Aspire Dashboard
    _logger.LogWarning(
        "API Error: {Method} {Uri} -> {StatusCode} - {Title}: {Detail}",
        request.Method,
        request.RequestUri?.AbsolutePath,
        response.StatusCode,
        t_Message.Title ?? "Unknown Error",
        t_Message.Detail ?? string.Empty);

    // Resolve NotificationHelper from the current scope and show toast
    using var t_Scope = _serviceProvider.CreateScope();
    var t_Notification = t_Scope.ServiceProvider.GetRequiredService<NotificationHelper>();

    // Map severity based on status code category
    var t_Severity = response.StatusCode switch
    {
        >= 500 => Severity.Error,
        >= 400 => Severity.Warning,
        _      => Severity.Info
    };

    t_Notification.ShowError($"{t_Message.Title}: {t_Message.Detail}");
}
```

This method performs three key operations: (1) Parses the response body as ProblemDetails JSON to extract structured error fields; (2) Logs the error with structured parameters for Aspire Dashboard visibility; (3) Resolves `NotificationHelper` from a child scope and displays an error toast. The severity mapping uses 5xx → Error, 4xx → Warning, which provides visual distinction between server errors and client validation failures. Note that we always call `ShowError()` regardless of severity because the message content itself conveys whether it's a user action (validation) or system failure.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 6. Implement the `ParseProblemDetailsAsync` private method in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs`. Add this after `HandleErrorResponseAsync`:

```csharp
private static async Task<ProblemDetailsMessage> ParseProblemDetailsAsync(HttpResponseMessage response)
{
    try
    {
        var t_Body = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(t_Body))
            return new ProblemDetailsMessage("Request Failed", $"Server returned {(int)response.StatusCode} with no details.");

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
    catch (JsonException ex)
    {
        // Response body is not valid JSON — fall back to status code message
        return new ProblemDetailsMessage("Request Failed", $"HTTP {(int)response.StatusCode} - could not parse error details.");
    }
}

/// <summary>
/// Lightweight representation of RFC 7807 ProblemDetails for display purposes.
/// </summary>
readonly record struct ProblemDetailsMessage(string Title, string Detail);
```

This method reads the response body and attempts to parse it as JSON matching the RFC 7807 ProblemDetails format with `title` and `detail` fields. The backend API (from PH7-T08) returns structured ProblemDetails for all errors, so this parsing should succeed in normal operation. If the body is not valid JSON or is empty, a fallback message using the status code is returned — ensuring we never crash on malformed error responses. Using `JsonDocument` (not `System.Text.Json.JsonSerializer.Deserialize<T>`) avoids needing a separate DTO class and handles partial ProblemDetails gracefully with `TryGetProperty`. The `readonly record struct` for `ProblemDetailsMessage` is lightweight, stack-allocated, and immutable — ideal for this transient parsing result.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 3: Handle Network Exceptions (Timeouts, DNS Failures)

- Step 7. Update the `SendAsync` override in `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs` to also catch network-level exceptions that occur before a response is received. Replace the existing `SendAsync` method with this enhanced version:

```csharp
protected override async Task<HttpResponseMessage> SendAsync(
    HttpRequestMessage request, CancellationToken cancellationToken)
{
    try
    {
        var t_Response = await base.SendAsync(request, cancellationToken);

        if (!t_Response.IsSuccessStatusCode)
        {
            await HandleErrorResponseAsync(t_Response, request);
        }

        return t_Response;
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        _logger.LogError(
            ex,
            "API Request Exception: {Method} {Uri}",
            request.Method,
            request.RequestUri?.AbsolutePath);

        // Show network error toast for user-facing failures
        if (ex is HttpRequestException || ex is TaskCanceledException)
        {
            using var t_Scope = _serviceProvider.CreateScope();
            var t_Notification = t_Scope.ServiceProvider.GetRequiredService<NotificationHelper>();
            t_Notification.ShowError($"Network error: {ex.Message}");
        }

        throw; // Re-throw to preserve exception propagation
    }
}
```

The try-catch block around `base.SendAsync()` catches exceptions that occur before a response is received — such as DNS resolution failures, connection refused errors, and request timeouts. These manifest as `HttpRequestException` or `TaskCanceledException`. We exclude `OperationCanceledException` from the catch filter because it indicates the user explicitly cancelled the operation (e.g., navigation away), which should not trigger an error toast. Network errors are logged at Error level for Aspire Dashboard visibility, and a toast is shown to inform the user of connectivity issues. The exception is re-thrown after logging to preserve normal error propagation — the calling code still receives the failure.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend, troubleshooting-blazor-wasm

### Phase 4: Register ApiErrorInterceptor in Program.cs

- Step 8. In `SimpleTicketSystem.Frontend/Program.cs`, add the using directive for the Services namespace at the top of the file (if not already present from PH11-T03). Check existing imports and add if missing:

```csharp
using SimpleTicketSystem.Frontend.Services;
```

This import is required so that `ApiErrorInterceptor` resolves in the DI registration call. If this using directive was already added by PH14-T01 (for NotificationHelper) or PH11-T03, skip this step.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 9. In `SimpleTicketSystem.Frontend/Program.cs`, register the `ApiErrorInterceptor` as a scoped service and chain it to the "Api" HttpClient using `.AddHttpMessageHandler<T>()`. Find the existing `AddHttpClient("Api", ...)` block (from PH11-T04) and append the handler registration. The updated block should look like:

```csharp
t_Builder.Services.AddScoped<ApiErrorInterceptor>();

t_Builder.Services.AddHttpClient("Api", client =>
{
    var t_ApiUrl = t_Builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException("ApiBaseUrl configuration is missing.");
    client.BaseAddress = new Uri(t_ApiUrl);
})
.AddHttpMessageHandler<ApiErrorInterceptor>();
```

The handler is registered with `AddScoped` lifetime matching the handler scope created by IHttpClientFactory. The `.AddHttpMessageHandler<ApiErrorInterceptor>()` call chains the interceptor into the "Api" client's outgoing request pipeline. Every request made via `_httpClientFactory.CreateClient("Api")` — which is what TicketApiClient uses internally — will pass through this interceptor. If multiple handlers are chained, they execute in reverse order (last added = closest to the network). Since ApiErrorInterceptor is the only handler registered here, it wraps all API requests directly.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 5: Build and Verify Compilation

- Step 10. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that: (a) `ApiErrorInterceptor` compiles with correct using directives for `System.Net.Http`, `System.Text.Json`, `MudBlazor`, and `Microsoft.Extensions.Logging`; (b) the `SendAsync` override signature matches `DelegatingHandler.SendAsync`; (c) `JsonDocument.Parse` resolves correctly; (d) `ProblemDetailsMessage` readonly record struct compiles; (e) the handler registration in `Program.cs` chains correctly with `.AddHttpMessageHandler<ApiErrorInterceptor>()`; (f) no conflicts exist between the interceptor and existing TicketApiClient code.

- Relevant Skills: setup-dotnet-project, csharp-code-style, troubleshooting-blazor-wasm

### Phase 6: Verify Interceptor Works at Runtime

- Step 11. Start the AppHost and test the error interceptor by triggering various API error scenarios through the Blazor UI. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to the Overview page (`/`) and perform these verification steps:

1. **Validation Error (400):** Create a ticket with an invalid dependency ID (e.g., DependsOnIds referencing a non-existent ticket). The backend should return 400 ProblemDetails. Verify: (a) a red error toast appears with the ProblemDetails title and detail text, (b) the error is logged in the Aspire Dashboard under structured logs for `ApiErrorInterceptor`, (c) the creation still fails as expected (the interceptor does not suppress the exception — it only adds visibility).

2. **Not Found Error (404):** Navigate to EditTicket with a non-existent ticket ID by manually entering `/tickets/99999/edit` in the browser URL. The page should load, attempt to fetch the ticket via `GetByIdAsync(99999)`, receive 404, and display an error toast. Verify: (a) the toast shows "Not Found" or similar ProblemDetails content, (b) the page does not crash — it handles the null response gracefully.

3. **Invalid Status Transition (400):** Create a ticket with status "Draft", then try to change its status to "Completed" (skipping intermediate steps). The backend should reject this with 400 ProblemDetails per config-driven validation from PH6-T09. Verify: (a) an error toast appears describing the invalid transition, (b) the ticket status remains unchanged in the UI.

4. **Network Error:** Stop the AppHost (Ctrl+C), then refresh the browser page. The frontend will attempt to load tickets but cannot reach the API. Verify: (a) a network error toast appears with "Network error" prefix, (b) the application does not crash — it continues running despite the connectivity failure.

5. **Aspire Dashboard Telemetry:** Open the Aspire Dashboard and check structured logs for entries from `SimpleTicketSystem.Frontend.Services.ApiErrorInterceptor`. Verify that failed requests are logged with method, URI, status code, title, and detail fields visible in the dashboard.

- Relevant Skills: setup-dotnet-project, csharp-code-style, troubleshooting-blazor-wasm, best-practices-aspnet-core-telemetry

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/ApiErrorInterceptor.cs` — verify it contains: (a) class extending `DelegatingHandler`, (b) constructor accepting `ILogger<ApiErrorInterceptor>` and `IServiceProvider`, (c) `SendAsync` override with try-catch for network exceptions, (d) `HandleErrorResponseAsync` method that parses ProblemDetails and shows toast via NotificationHelper, (e) `ParseProblemDetailsAsync` using `JsonDocument` to extract `title` and `detail` fields, (f) `readonly record struct ProblemDetailsMessage`
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Program.cs` — verify: (a) `using SimpleTicketSystem.Frontend.Services;` is present, (b) `AddScoped<ApiErrorInterceptor>()` registration exists, (c) `.AddHttpMessageHandler<ApiErrorInterceptor>()` is chained to the "Api" HttpClient
- Verification Step 4. Start AppHost and trigger a 400 validation error — verify an error toast appears with ProblemDetails content from the backend response
- Verification Step 5. Stop the API server and refresh the frontend — verify a network error toast appears without crashing the application

## Depends On
PH14-T01 (Add MudBlazor Snackbar for Toast Notifications — provides `NotificationHelper` service that this interceptor depends on for displaying toast messages)

## References
- [Microsoft Learn - HttpClient DelegatingHandler](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests?view=aspnetcore-10.0#use-outgoing-request-middleware) — Official guide for creating outgoing request middleware with `DelegatingHandler` and chaining handlers via `AddHttpMessageHandler`
- [RFC 7807 - Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc7807.html) — Specification for the ProblemDetails JSON format returned by the backend API (title, detail, status, instance fields)
- [HttpClientFactory Message Handler Scopes](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory#message-handler-scopes-in-ihttpclientfactory) — Critical documentation explaining that DelegatingHandlers run in isolated DI scopes and cannot directly access application scoped services; requires `IServiceProvider.CreateScope()` workaround
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) — Error response contracts including ProblemDetails format for all non-success responses
- [Implementation Plan Phase 14](implementation_plan.md#phase-14-blazor-frontend---error-handling-and-polish) — PH14-T02 implements HTTP error interceptor in TicketApiClient
- Consideration: The interceptor does NOT suppress exceptions — it only adds visibility (toast + logging). The calling code (TicketApiClient methods like `EnsureSuccessStatusCode()`) still throws on non-2xx responses. This is intentional: the interceptor augments error handling without changing existing control flow. If we swallowed errors, UI components would not know that a request failed and might render stale data.
- Consideration: `OperationCanceledException` is excluded from the catch filter because it indicates user-initiated cancellation (e.g., navigating away during an API call). Showing an error toast for cancelled requests would be confusing UX noise.
- Evaluation: A `DelegatingHandler` was chosen over adding try-catch blocks in each TicketApiClient method because it centralizes error handling in one place, ensuring consistent behavior across all current and future API methods without code duplication. The handler also catches network-level exceptions (timeouts, DNS failures) that individual methods might not anticipate.

## Technology
C#, .NET 10, Blazor WebAssembly, DelegatingHandler, HttpClient, System.Text.Json, ProblemDetails (RFC 7807), MudBlazor, IMudSnackbar, ASP.NET Core DI, Azure Aspire
