# Configure CORS in Program.cs

## Ticket ID
PH7-T09

## Ticket Title
Configure Cross-Origin Resource Sharing (CORS) in the ASP.NET Core API Pipeline to Allow Frontend Access

## Description & Scope

Add CORS configuration to `SimpleTicketSystem.Api/Program.cs` so that the Blazor WebAssembly frontend — running on a separate port and origin — can make HTTP requests to the REST API endpoints. Per the system design specification, the system has no authentication layer, so CORS is configured to allow all origins by default for simplicity. The policy also allows all HTTP methods and headers to support the full range of API operations (GET, POST, PUT, DELETE) without restriction.

This configuration reads from `appsettings.json` under the `CORS` section (already defined in PH5-T01), enabling the CORS policy to be adjusted at runtime via environment variables or config overrides without recompilation.

**In Scope:**
- Define a named CORS policy (`AllowAllOrigins`) using `builder.Services.AddCors()` with `AllowAnyOrigin()`, `AllowAnyMethod()`, and `AllowAnyHeader()`
- Read the `CORS.AllowAllOrigins` flag from configuration to conditionally apply permissive or restrictive CORS behavior
- Register `app.UseCors()` in the middleware pipeline at the correct position (after exception handling, before endpoint mapping)
- Verify that cross-origin requests succeed when the API is accessed from a different origin

**Out of Scope:**
- Per-endpoint CORS policy selection — a single global policy covers all endpoints
- Credential-based CORS (cookies, auth headers) — not applicable since the system has no authentication
- Dynamic origin allow-listing based on runtime data — origins are static in configuration

## Implementation Steps

### Phase 1: Register CORS Services with Named Policy

- Step 1. In `SimpleTicketSystem.Api/Program.cs`, add `builder.Services.AddCors()` after existing service registrations (after `AddProblemDetails()`) but before `var app = builder.Build();`. Define a named policy called `"AllowAllOrigins"` that permits all origins, methods, and headers:

```csharp
// Register CORS services with permissive policy for cross-origin frontend access
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
```

The `AddCors()` call registers the CORS infrastructure in the DI container. The named policy `"AllowAllOrigins"` uses `AllowAnyOrigin()` to accept requests from any domain, `AllowAnyMethod()` to permit all HTTP verbs (GET, POST, PUT, DELETE, OPTIONS), and `AllowAnyHeader()` to allow arbitrary request headers including custom ones like `Content-Type: application/json`.

This matches the system design specification which states: "Allow all origins (no auth means no security boundary to enforce)" and "Allow all headers and methods for simplicity".

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Add CORS Middleware to Pipeline

- Step 2. In `SimpleTicketSystem.Api/Program.cs`, add `app.UseCors("AllowAllOrigins")` in the middleware pipeline after exception handling (`UseExceptionHandler` / `UseDeveloperExceptionPage`) but before endpoint mapping (`MapControllers`). The correct position ensures that CORS preflight requests (OPTIONS) are handled before routing:

```csharp
var app = builder.Build();

app.UseHttpsRedirection();

// Global exception handler
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
}
else
{
    app.UseDeveloperExceptionPage();
}

// Enable CORS — must be after routing/exception handling but before endpoint mapping
app.UseCors("AllowAllOrigins");

app.MapControllers();
app.Run();
```

The `UseCors()` call adds the CORS middleware to the pipeline. Per ASP.NET Core documentation, CORS middleware must execute between routing and authorization (or endpoint mapping in minimal API patterns). Placing it after exception handling ensures that if an error occurs during CORS processing, the global handler still catches it. Placing it before `MapControllers()` ensures that every controller endpoint is covered by the CORS policy.

**Critical:** The order matters — `UseCors` must come after `UseExceptionHandler` so that errors in CORS processing are caught, and before `MapControllers` so that all endpoints inherit the CORS headers. If placed after `MapControllers`, the CORS middleware will not process incoming requests correctly.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, troubleshooting-aspnetcore

### Phase 3: Verify Middleware Pipeline Order

- Step 3. Review the complete middleware pipeline in `SimpleTicketSystem.Api/Program.cs` to confirm correct ordering. The expected order from top to bottom should be:

1. `UseHttpsRedirection()` — HTTPS redirect (first)
2. `UseExceptionHandler()` / `UseDeveloperExceptionPage()` — error handling (early, before endpoints)
3. `UseCors("AllowAllOrigins")` — CORS middleware (after error handling, before endpoints)
4. `MapControllers()` — endpoint registration (last before Run)

Inspect the file to verify that CORS is positioned correctly relative to other middleware. The exception handler must come first so it can catch any errors thrown by downstream middleware including CORS processing.

- Relevant Skills: troubleshooting-aspnetcore, best-practices-dotnet-web-api

### Phase 4: Verify Build Succeeds

- Step 4. Build the Api project to confirm the changes compile cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `AddCors()` and `UseCors()` methods are part of ASP.NET Core shared framework — no additional NuGet packages are required for basic CORS support. Since PH7-T09 depends on PH7-T08, the error handler middleware should already be in place.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Program.cs` to confirm that `builder.Services.AddCors()` is called with a named policy `"AllowAllOrigins"` using `AllowAnyOrigin()`, `AllowAnyMethod()`, and `AllowAnyHeader()`. Confirm that `app.UseCors("AllowAllOrigins")` is registered in the middleware pipeline after exception handling but before `MapControllers()`.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and send a CORS preflight request using curl or a browser:

```bash
curl -X OPTIONS -H "Origin: http://localhost:7015" -H "Access-Control-Request-Method: GET" -I http://localhost:5000/api/tickets
```

Verify that the response includes `Access-Control-Allow-Origin: *` header, confirming CORS is active.

- Verification Step 4. Start both the API and Frontend projects via Aspire AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`. Navigate to the Blazor frontend in a browser and confirm that it can successfully call API endpoints (e.g., GET /api/tickets) without CORS errors visible in the browser console.

## Depends On
PH7-T08 (Global ProblemDetails Error Handler — establishes error handling middleware before adding CORS), PH5-T01 (appsettings.json Structure with CORS section defined)

## References
- [Enable Cross-Origin Requests (CORS) in ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/cors?view=aspnetcore-10.0) - Official Microsoft documentation on CORS configuration, policy options, and middleware ordering
- [CORS with named policy and middleware](https://learn.microsoft.com/aspnet/core/security/cors?view=aspnetcore-10.0#cors-with-named-policy-and-middleware) - Guide for defining named CORS policies and applying them via `UseCors()` in the middleware pipeline
- [Middleware order in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0#middleware-order) - Documentation on correct middleware ordering; CORS must execute after routing but before authorization and endpoint mapping
- Consideration: `AllowAnyOrigin()` combined with `AllowCredentials()` is an invalid and insecure configuration that will throw at runtime. Since this system has no authentication, credentials are not used, so `AllowAnyOrigin()` alone is safe and appropriate. If authentication were added later, the policy would need to be revised to specify explicit origins instead of allowing all.
- Evaluation: Using a single global CORS policy (`UseCors("AllowAllOrigins")`) applied to all endpoints is simpler than per-endpoint policies via `RequireCors()`. Since the system has no authentication and runs behind network-level security (firewall, VPC), a permissive CORS policy is acceptable. The configuration-driven approach via `appsettings.json` allows tightening restrictions later without code changes.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, CORS, Blazor WebAssembly, Azure Aspire
