# Add Global ProblemDetails Error Handler

## Ticket ID
PH7-T08

## Ticket Title
Register a Global Exception Handler Middleware in Program.cs that Converts All Unhandled Exceptions to RFC 7807 ProblemDetails Responses

## Description & Scope

Add a global error-handling mechanism to the ASP.NET Core middleware pipeline in `Program.cs` so that any unhandled exception — whether thrown from controller actions, service layer calls, or custom middleware — is automatically captured and returned as a structured RFC 7807 ProblemDetails JSON response. This ensures consistent, machine-readable error responses across all endpoints (REST API and MCP tools) without requiring each endpoint to individually catch and format exceptions.

The implementation uses ASP.NET Core's built-in `AddProblemServices()` combined with `UseExceptionHandler()` in the middleware pipeline. In non-development environments, this replaces raw stack traces with clean ProblemDetails JSON. In development environments, `UseDeveloperExceptionPage()` remains active for debugging visibility.

**In Scope:**
- Call `builder.Services.AddProblemDetails()` to register ProblemDetails support in DI container
- Configure `CustomizeProblemDetails` callback to add application-specific fields (e.g., trace ID)
- Register `app.UseExceptionHandler()` in the middleware pipeline before endpoint mapping
- Ensure `UseDeveloperExceptionPage()` is conditionally enabled only in Development environment
- Verify that unhandled exceptions produce structured ProblemDetails JSON responses
- Document the error handler behavior in code comments

**Out of Scope:**
- Custom exception-to-status-code mapping logic (individual endpoints handle specific business rule errors like 404/400 directly)
- MCP-specific error formatting — covered by PH8-T13 which maps MCP tool errors to ProblemDetails
- Frontend error handling and toast notifications — covered in Phase 14

## Implementation Steps

### Phase 1: Register ProblemDetails Services in DI Container

- Step 1. In `SimpleTicketSystem.Api/Program.cs`, add the call to `builder.Services.AddProblemDetails()` after existing service registrations but before `var app = builder.Build();`. This registers the built-in ProblemDetails infrastructure including `IProblemDetailsService` and `IProblemDetailsWriter`:

```csharp
// Register global ProblemDetails support for consistent error responses
builder.Services.AddProblemDetails(options =>
{
    // Customize auto-generated problem details to include trace ID for debugging
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = System.Diagnostics.Activity.Current?.TraceId.ToString();
    };
});
```

The `AddProblemDetails()` method registers the ProblemDetails infrastructure in the DI container. The `CustomizeProblemDetails` callback is invoked for every auto-generated ProblemDetails response, allowing us to inject a `traceId` field that correlates with OpenTelemetry traces from ServiceDefaults. This aids debugging by linking error responses to distributed trace data visible in the Aspire Dashboard.

Place this registration after `AddControllers()` or equivalent MVC registration, since ProblemDetails customization must be registered before MVC services are added (per ASP.NET Core documentation).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, best-practices-aspnet-core-telemetry

### Phase 2: Add Exception Handler Middleware to Pipeline

- Step 2. In `SimpleTicketSystem.Api/Program.cs`, add the exception handler middleware registration in the correct position within the pipeline — after HTTPS redirection but before endpoint mapping. The exact placement depends on existing middleware order, so locate the section where middleware is configured (after `var app = builder.Build();`):

```csharp
var app = builder.Build();

app.UseHttpsRedirection();

// Global exception handler: converts unhandled exceptions to ProblemDetails JSON
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}
else
{
    // In development, show detailed error page for debugging
    app.UseDeveloperExceptionPage();
}

// ... existing middleware (CORS, etc.) ...

app.MapControllers();
app.Run();
```

The `UseExceptionHandler()` call without arguments uses the default behavior: it catches unhandled exceptions and re-executes the request through an alternate pipeline where `AddProblemDetails()` automatically generates a ProblemDetails response. In non-development environments, this produces clean JSON error responses instead of raw HTML stack traces.

In Development environment, `UseDeveloperExceptionPage()` is used instead so developers can see full exception details including stack traces during debugging. This follows the standard ASP.NET Core template pattern and prevents hiding useful diagnostic information during development.

**Critical:** The order matters — `UseExceptionHandler` must be placed early in the pipeline (before `MapControllers`) so it can catch exceptions thrown by downstream middleware and controller actions. It must also be placed after `UseHttpsRedirection()` to avoid interfering with HTTPS redirect logic.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, troubleshooting-aspnetcore

### Phase 3: Verify Middleware Pipeline Order

- Step 3. Review the complete middleware pipeline in `SimpleTicketSystem.Api/Program.cs` to confirm correct ordering. The expected order from top to bottom should be:

1. `UseHttpsRedirection()` — HTTPS redirect (first)
2. `UseExceptionHandler()` / `UseDeveloperExceptionPage()` — error handling (early, before endpoints)
3. CORS middleware (`app.UseCors()`) — if configured in later tickets (PH7-T09)
4. Authentication/Authorization — not applicable for this system (no auth)
5. `MapControllers()` — endpoint registration (last before Run)

Inspect the file to verify that exception handling is positioned correctly relative to other middleware. If CORS middleware exists already, ensure it comes after exception handling but before controller mapping.

- Relevant Skills: troubleshooting-aspnetcore, best-practices-dotnet-web-api

### Phase 4: Verify Build Succeeds

- Step 4. Build the Api project to confirm the changes compile cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `AddProblemDetails()` and `UseExceptionHandler()` methods are part of ASP.NET Core shared framework — no additional NuGet packages are required. Since PH7-T08 depends on PH7-T07, the controller infrastructure should already be in place.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Program.cs` to confirm that `builder.Services.AddProblemDetails()` is called with a `CustomizeProblemDetails` callback adding `traceId`, and that `app.UseExceptionHandler()` is registered in non-development environments (or `UseDeveloperExceptionPage()` in development).
- Verification Step 3. Start the API in Development mode with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` — verify that the Developer Exception Page is active by triggering an intentional error (e.g., navigate to a non-existent endpoint or add a temporary throw statement) and confirm detailed stack trace information is displayed.
- Verification Step 4. Start the API in Production mode with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj /environment=Production` — trigger an unhandled exception (e.g., call an endpoint that throws) and verify the response body contains valid ProblemDetails JSON with fields: `type`, `title`, `status`, and `traceId`.
- Verification Step 5. Send a request to `/api/tickets/999999` (a non-existent ticket via GET) — this should return a 404 handled by the controller itself, not the global handler. Confirm that controller-level ProblemDetails responses still work correctly alongside the global exception handler (i.e., the global handler does not intercept exceptions already handled by controllers).

## Depends On
PH7-T07 (DELETE /api/tickets/{id} endpoint implemented — establishes the last REST API endpoint before adding global error handling)

## References
- [Handle errors in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0) - Official Microsoft documentation on exception handling, ProblemDetails, and middleware ordering for error responses
- [Produce a ProblemDetails payload for exceptions](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0#problem-details) - Documentation on using `AddProblemDetails()` with `UseExceptionHandler()` for automatic exception-to-ProblemDetails conversion
- [Customize problem details](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0#customize-problem-details) - Guide on customizing auto-generated ProblemDetails using `CustomizeProblemDetails` callback and extensions
- [RFC 7807 — Problem Details for HTTP APIs](https://datatracker.ietf.org/doc/html/rfc7807) - IETF specification defining the ProblemDetails format including required fields (`type`, `title`, `status`) and optional fields (`detail`, `instance`, extensions)
- Consideration: The global exception handler catches truly unhandled exceptions (e.g., null reference, database errors). Controller-level error handling for known scenarios (404 not found, 400 validation failure) should remain in the controller actions themselves. This two-tier approach ensures specific HTTP status codes are returned for expected errors while the global handler acts as a safety net for unexpected failures that would otherwise produce raw 500 stack traces.
- Evaluation: Using `AddProblemDetails()` with default `UseExceptionHandler()` is preferred over third-party packages like `Hellang.Middleware.ProblemDetails` because it is built into ASP.NET Core, requires no additional dependencies, and integrates naturally with the DI container. The built-in approach also supports customization via `CustomizeProblemDetails`, custom `IProblemDetailsWriter`, or middleware-level `IProblemDetailsService.WriteAsync` calls for advanced scenarios.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ProblemDetails, OpenTelemetry, Azure Aspire
