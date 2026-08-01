# Add Health Check Registration for EF Core Database in ServiceDefaults

## Ticket ID
PH2-T05

## Ticket Title
Add Health Check Registration Extension Method for EF Core DbContext in ServiceDefaults Library

## Description & Scope

Extend the `SimpleTicketSystem.ServiceDefaults` shared library with a health check extension method that registers an EF Core DbContext-based database availability probe. This allows consuming projects (e.g., the API) to easily add a database health check by specifying their DbContext type, without needing to know the internals of the health check framework.

The existing `AddDefaultHealthChecks()` in [`Extensions.cs`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:68) already registers a basic "self" liveness check and maps `/health` and `/alive` endpoints via [`MapDefaultEndpoints`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:77). This ticket adds the EF Core database health check capability on top of that foundation.

**In Scope:**
- Add `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` NuGet package to ServiceDefaults project
- Create a new extension method `AddEfCoreHealthCheck<TContext>()` in Extensions.cs that calls `AddDbContextCheck<TContext>()` for the given DbContext type
- Ensure the extension integrates with the existing health check infrastructure (reuses `/health` endpoint already mapped by `MapDefaultEndpoints`)

**Out of Scope:**
- Creating custom `IHealthCheck` implementations (use built-in EF Core health check)
- Modifying the `/health` endpoint path or response format
- API project registration of the health check (the API will call this extension method in a later phase)
- Health check publisher configuration

## Implementation Steps

### Phase 1: Package Dependencies

- Step 1. Add the `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` NuGet package to the ServiceDefaults project using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`. This provides the `AddDbContextCheck<TContext>()` extension method for EF Core health probes that call `CanConnectAsync()` by default.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Extension Method Implementation

- Step 2. In `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add the using directive `using Microsoft.Extensions.DependencyInjection;` at the top of the file if not already present (verify existing imports first — line 3 already has this). Also verify that `Microsoft.Extensions.Diagnostics.HealthChecks` namespace is available transitively through the NuGet package added in Step 1.
- Relevant Skills: csharp-code-style

- Step 3. In `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add a new public static extension method inside the `Extensions` class named `AddEfCoreHealthCheck<TBuilder, TContext>` where `TBuilder : IHostApplicationBuilder` and `TContext : DbContext`. This method calls `Builder.Services.AddHealthChecks().AddDbContextCheck<TContext>()` to register the EF Core database health check for the specified context type. The health check name will default to the type name of `TContext`. Place this method after the existing `AddDefaultHealthChecks` method (after line 75).
- Relevant Skills: csharp-code-style

### Phase 3: Build Verification

- Step 4. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm zero compilation errors.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm the project compiles with zero errors and zero warnings treated as errors.
- Verification Step 2. Inspect `SimpleTicketSystem.ServiceDefaults/Extensions.cs` and confirm: (a) the new method `AddEfCoreHealthCheck<TBuilder, TContext>` exists inside the `Extensions` class, (b) it has generic constraints `TBuilder : IHostApplicationBuilder` and `TContext : DbContext`, (c) it calls `AddDbContextCheck<TContext>()` on the health checks builder.
- Verification Step 3. Verify that the existing methods (`AddServiceDefaults`, `ConfigureOpenTelemetry`, `AddDefaultHealthChecks`, `MapDefaultEndpoints`) remain unchanged and functional — no regressions introduced.
- Verification Step 4. (Integration test) In a temporary console app or the API project, call `builder.AddEfCoreHealthCheck<AppDbContext>()` after calling `AddServiceDefaults()`, then start the app and hit `/health` to confirm the response includes both the "self" check and the EF Core DbContext check with status "Healthy".

## Depends On
PH2-T04 (Implement EF Core Retry Policy — the retry policy extension must be available before adding health checks that depend on DbContext configuration)

## References
- [Microsoft: Health checks in ASP.NET Core - Entity Framework Core DbContext probe](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0#entity-framework-core-dbcontext-probe) — Official documentation on `AddDbContextCheck<TContext>()`, explaining that it calls `CanConnectAsync()` by default and uses the type name as the health check name.
- [Microsoft: Health checks in ASP.NET Core - Basic health probe](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0#basic-health-probe) — Overview of health check registration and endpoint mapping.
- Consideration: The EF Core health check uses `CanConnectAsync()` by default, which opens a lightweight connection to verify database availability. This is preferred over running custom queries (like `SELECT 1`) since it avoids unnecessary query overhead on the database during health probes.
- Consideration: The health check endpoint `/health` is already mapped in `MapDefaultEndpoints`. Adding a new health check registration automatically includes it in the `/health` response — no additional endpoint mapping is needed.
- Evaluation: Using the built-in `AddDbContextCheck<TContext>()` from Microsoft's official package rather than a third-party library (like AspNetCore.Diagnostics.HealthChecks) follows the approved library guidelines and reduces external dependencies.

## Technology
C#, .NET 10, ASP.NET Core Health Checks, Entity Framework Core, SQLite, Azure Aspire ServiceDefaults
