# Create TicketsController Base Structure

## Ticket ID
PH7-T02

## Ticket Title
Create the `TicketsController` Class with Route Configuration and ITicketService Injection for the REST API Layer

## Description & Scope

Define the base structure of the `TicketsController` class in the `SimpleTicketSystem.Api/Controllers` directory. This controller will serve as the entry point for all ticket CRUD operations exposed via HTTP endpoints at `/api/tickets`. The controller will be configured with `[ApiController]` and `[Route("api/tickets")]` attributes, inject `ITicketService` via constructor dependency injection, and include proper XML documentation comments for Swagger integration.

This ticket establishes only the controller skeleton — no action methods are implemented yet (those follow in PH7-T03 through PH7-T07). The goal is to have a compiling, route-registered controller ready for endpoint implementation.

**In Scope:**
- Create the `Controllers` directory under `SimpleTicketSystem.Api/` if it does not exist
- Define the `TicketsController` class with `[ApiController]` and `[Route("api/tickets")]` attributes
- Inject `ITicketService` via constructor dependency injection as a private readonly field
- Add XML documentation comments on the class for Swagger UI integration
- Verify the controller compiles and routes are registered by ASP.NET Core MVC

**Out of Scope:**
- Implementing individual endpoint action methods (covered by PH7-T03 through PH7-T07)
- Adding model validation, error handling, or ProblemDetails responses (covered by subsequent tickets)
- Configuring CORS or global error handling (covered by PH7-T08 and PH7-T09)

## Implementation Steps

### Phase 1: Create Controllers Directory

- Step 1. Create the directory `SimpleTicketSystem.Api/Controllers/` to hold REST API controller code following the recommended project structure from SDS section 13. Run this command:

```bash
mkdir SimpleTicketSystem.Api\Controllers
```

This creates the folder where `TicketsController.cs` will reside, matching the expected project layout documented in the system design specification. ASP.NET Core's `[ApiController]` attribute and controller discovery convention expect controllers to be part of the API project assembly; placing them in a dedicated `Controllers/` subdirectory improves organization without affecting auto-discovery.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

### Phase 2: Create TicketsController File with Namespace and Using Directives

- Step 2. Create the file `SimpleTicketSystem.Api/Controllers/TicketsController.cs` with the namespace declaration and required using directives:

```csharp
using Microsoft.AspNetCore.Mvc;
using SimpleTicketSystem.Api.Services;

namespace SimpleTicketSystem.Api.Controllers;
```

The `Microsoft.AspNetCore.Mvc` import provides `[ApiController]`, `[Route]`, and base class `Controller`. The `SimpleTicketSystem.Api.Services` import is needed to reference `ITicketService` for dependency injection. The file uses the namespace `SimpleTicketSystem.Api.Controllers` consistent with the project's naming convention (`SimpleTicketSystem.Api` root + subdirectory name). Implicit usings from .NET 10 provide `System`, `System.Threading.Tasks`, and other common namespaces without explicit imports.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Define Controller Class Declaration with Attributes and XML Documentation

- Step 3. In `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the class declaration with route attributes and XML documentation comments:

```csharp
/// <summary>
/// REST API controller for ticket CRUD operations at /api/tickets.
/// Provides endpoints for listing, creating, updating, deleting, and querying tickets.
/// </summary>
[ApiController]
[Route("api/tickets")]
public class TicketsController : Controller
{
}
```

The `[ApiController]` attribute enables convention-based behaviors specific to APIs: automatic HTTP 400 responses for invalid model binding, binding source inference for parameters and return values, and ProblemDetails filter registration. The `[Route("api/tickets")]` attribute sets the base route prefix so all action methods within this controller will be scoped under `/api/tickets`. The class inherits from `Controller` (not ControllerBase) to access both typed `OkObjectResult`, `CreatedAtRoute`, etc., helpers and full model binding support. XML comments on the class will appear in Swagger UI as the controller-level description.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Constructor with ITicketService Dependency Injection

- Step 4. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add a private readonly field for `ITicketService` and a constructor that accepts it via DI:

```csharp
/// <summary>
/// REST API controller for ticket CRUD operations at /api/tickets.
/// Provides endpoints for listing, creating, updating, deleting, and querying tickets.
/// </summary>
[ApiController]
[Route("api/tickets")]
public class TicketsController : Controller
{
    private readonly ITicketService _ticketService;

    /// <summary>
    /// Initializes a new instance of <see cref="TicketsController"/>.
    /// </summary>
    /// <param name="ticketService">The ticket service for business logic operations.</param>
    public TicketsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }
}
```

ASP.NET Core's DI container will automatically resolve `ITicketService` at runtime since it was registered as `AddScoped<ITicketService, TicketService>()` in PH6-T13. The constructor follows the standard pattern: private readonly field named with underscore prefix, assigned directly from the parameter without null-check (since DI guarantees non-null for required services). XML comments on the constructor and parameter will enhance Swagger documentation quality.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Build Succeeds

- Step 5. Build the Api project to confirm the controller compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. ASP.NET Core's MVC service discovery will automatically find `TicketsController` at runtime since it is a public class ending in "Controller" within the API project assembly — no explicit controller registration is needed. The `[ApiController]` and `[Route("api/tickets")]` attributes are compile-time only and do not require additional configuration.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm it contains: `[ApiController]`, `[Route("api/tickets")]`, inherits from `Controller`, has a private readonly `ITicketService` field, and a constructor accepting `ITicketService`.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and verify the application starts without errors — confirming that MVC controller discovery found TicketsController and route registration succeeded (no startup exception about missing dependencies).
- Verification Step 4. Check Swagger UI at `/swagger` — the `TicketsController` should appear as a grouped section even though no action methods are defined yet, confirming the controller is registered with Swashbuckle.

## Depends On
PH7-T01 (Swagger/OpenAPI NuGet package added — required for API documentation integration)

## References
- [ASP.NET Core MVC controllers](https://learn.microsoft.com/aspnet/core/mvc/controllers/) - Official Microsoft guide on creating and configuring MVC controllers in ASP.NET Core
- [ApiController attribute behavior](https://learn.microsoft.com/aspnet/core/web-api/basic-http-controller#apicontroller-attribute) - Details on convention-based behaviors enabled by `[ApiController]` including automatic 400 responses and binding source inference
- [Route attribute for URL routing](https://learn.microsoft.com/aspnet/core/mvc/controllers/routing#route-attribute) - Documentation on attribute routing with the `[Route]` prefix pattern
- Consideration: The controller inherits from `Controller` rather than `ControllerBase`. While `ControllerBase` is lighter-weight (no model binding infrastructure), using `Controller` provides access to `ModelState`, `TempData`, and view-related members that may be useful for future enhancements. For a pure API project, either base class works since we won't use views.
- Consideration: Controller auto-discovery in ASP.NET Core finds all public classes ending in "Controller" within loaded assemblies. No explicit registration is needed — the controller will be picked up automatically by `AddControllers()` or `MapControllers()`. Since this project uses Minimal API with `[ApiController]` controllers, ensure that `AddControllers()` is called in Program.cs (or rely on `AddOpenApi()` which may not register MVC — a point to verify during implementation).
- Evaluation: Traditional MVC Controller was chosen over Minimal API endpoints for the ticket CRUD operations because the SDS explicitly specifies a `TicketsController` class structure. Controllers provide better organization for grouped endpoints sharing a route prefix, cleaner Swagger grouping, and more structured model binding compared to individual minimal API endpoint delegates.

## Technology
C#, .NET 10, ASP.NET Core MVC, ApiController, Entity Framework Core, SQLite, Azure Aspire
