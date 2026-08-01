# Register TicketService in DI Container

## Ticket ID
PH6-T13

## Ticket Title
Register `TicketService` as Scoped Service in ASP.NET Core DI Container via `Program.cs`

## Description & Scope

Add the dependency injection registration for [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs) → [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) in [`Program.cs`](SimpleTicketSystem.Api/Program.cs). This is the final step of Phase 6 (Service Layer Implementation), making the fully-implemented `TicketService` available for injection into controllers, MCP tools, and any other consumers throughout the application.

The service will be registered with **Scoped** lifetime — one instance per HTTP request — which aligns with its dependency on `AppDbContext` (also scoped). This ensures that each request gets a fresh DbContext and matching TicketService instance, preventing stale data or transaction boundary violations across requests.

**In Scope:**
- Add `builder.Services.AddScoped<ITicketService, TicketService>()` to [`Program.cs`](SimpleTicketSystem.Api/Program.cs) in the service registration section
- Verify that all constructor dependencies of `TicketService` are already registered in DI (AppDbContext from PH4-T08, IOptions<TicketWorkflowConfig> from PH5-T03, ILogger from ASP.NET Core defaults)
- Confirm the project builds successfully with zero compilation errors

**Out of Scope:**
- Creating or modifying the `TicketService` class itself (completed by PH6-T02 through PH6-T12)
- Creating or modifying the `ITicketService` interface (completed by PH6-T01)
- Consuming the service in controllers (PH7-Txx) or MCP tools (PH8-Txx) — those tickets will inject it
- Writing unit tests for DI resolution

## Implementation Steps

### Phase 1: Verify Prerequisite Dependencies Are Registered

- Step 1. Review [`Program.cs`](SimpleTicketSystem.Api/Program.cs) to confirm that all dependencies required by the `TicketService` constructor are already registered in the DI container. The `TicketService` constructor (from PH6-T02, Step 5) requires:
  - `AppDbContext` — Registered via PH4-T08 using `builder.Services.AddDbContext<AppDbContext>()` with SQLite connection string, retry policy, and WAL mode
  - `IOptions<TicketWorkflowConfig>` — Registered via PH5-T03 using `builder.Services.Configure<TicketWorkflowConfig>()`; ASP.NET Core automatically provides `IOptions<T>` for any registered config type
  - `ILogger<TicketService>` — Provided automatically by ASP.NET Core logging infrastructure; no explicit registration needed

  If any of these registrations are missing, the application will fail at startup with an `InvalidOperationException` ("Unable to resolve service"). Verify their presence before proceeding.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Add Using Directive for Services Namespace

- Step 2. At the top of [`Program.cs`](SimpleTicketSystem.Api/Program.cs), add a global using or file-scoped using directive to make `ITicketService` and `TicketService` available without fully qualified names:

```csharp
using SimpleTicketSystem.Api.Services;
```

This import brings both [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs) and [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) into scope. If the project already uses implicit global usings (defined in `GlobalUsings.g.cs` or a `.globalusings` file), check whether `SimpleTicketSystem.Api.Services` is already included — if so, this step can be skipped.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Register TicketService in DI Container

- Step 3. In [`Program.cs`](SimpleTicketSystem.Api/Program.cs), add the service registration line in the "Add services to the container" section (between `WebApplication.CreateBuilder(args)` and `builder.Build()`). Place it after the ServiceDefaults and DbContext registrations, following the dependency order:

```csharp
// Register TicketService with scoped lifetime (one instance per HTTP request)
builder.Services.AddScoped<ITicketService, TicketService>();
```

This registration tells ASP.NET Core DI to:
- Resolve `ITicketService` requests by creating a new `TicketService` instance
- Use **Scoped** lifetime so the service lives for the duration of one HTTP request (matching the scoped lifetime of `AppDbContext`)
- Automatically inject constructor parameters (`AppDbContext`, `IOptions<TicketWorkflowConfig>`, `ILogger<TicketService>`) from the container

Placing this registration after DbContext and configuration setup ensures that all dependencies are available when DI attempts to construct `TicketService`. The comment documents the lifetime choice for future maintainers.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Verify Build Success

- Step 4. Build the API project to confirm that the registration compiles cleanly and all types resolve correctly:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

Verify that:
- The build succeeds with zero errors and zero warnings
- `ITicketService` and `TicketService` are found in the `SimpleTicketSystem.Api.Services` namespace
- No type resolution or missing dependency errors occur
- The project references chain is intact (Api → ServiceDefaults for shared infrastructure)

If the build fails, check:
- Whether the Services directory exists with both interface and implementation files (created by PH6-T01/PH6-T02)
- Whether the using directive in Step 2 is present
- Whether constructor parameter types match the registered services exactly

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`Program.cs`](SimpleTicketSystem.Api/Program.cs) to confirm: (a) `using SimpleTicketSystem.Api.Services;` is present, (b) `builder.Services.AddScoped<ITicketService, TicketService>()` exists in the service registration section before `builder.Build()`
- Verification Step 3. If PH7-T02 (TicketsController) is complete, start the application via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and verify it starts without DI resolution errors — a missing dependency would cause an `InvalidOperationException` at startup
- Verification Step 4. Check Aspire Dashboard or console logs for any service registration warnings; confirm that `TicketService` appears in the DI service provider's registered services list

## Depends On
PH6-T12 (Robust DependsOn Parsing — final service layer implementation ticket; ensures TicketService is fully implemented before registration)

## References
- [ASP.NET Core Dependency Injection](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection) — Service lifetime guidelines (Scoped = per HTTP request, matching DbContext lifetime)
- [SDS Section 3 - Service Layer](system_design_specification.md#3-building-blocks) — TicketService as the central business logic component consumed by API endpoints and MCP tools
- [Implementation Plan Phase 6](implementation_plan.md#phase-6-service-layer-implementation) — PH6-T13 is the final ticket of the service layer phase

- Consideration: Using `AddScoped` (not `AddSingleton`) is critical because `TicketService` depends on `AppDbContext`, which is scoped. Registering TicketService as a singleton would cause the DbContext to outlive its intended scope, leading to disposed-context exceptions and stale data.
- Evaluation: Interface-based registration (`AsScoped<ITicketService, TicketService>()`) rather than concrete-type registration (`AddScoped<TicketService>()`) enables testability — unit tests can substitute a mock `ITicketService` without changing consumer code.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Dependency Injection, Entity Framework Core, SQLite
