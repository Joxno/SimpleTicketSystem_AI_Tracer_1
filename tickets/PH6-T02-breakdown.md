# Implement TicketService Skeleton

## Ticket ID
PH6-T02

## Ticket Title
Implement `TicketService` Class Skeleton with DI Dependencies and Stub Method Bodies for the Service Layer

## Description & Scope

Create the `TicketService` class in `SimpleTicketSystem.Api/Services/TicketService.cs` that implements the `ITicketService` interface (defined in PH6-T01). This ticket establishes the structural foundation of the service layer by wiring up dependency injection, adding required using directives, and providing compilable stub method bodies for all operations declared in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs).

This is a **skeleton** — full business logic (validation, transactions, circular dependency detection) will be added incrementally by subsequent PH6 tickets. The goal here is to get the service class compiling cleanly with all method signatures in place and DI properly configured.

**In Scope:**
- Create `SimpleTicketSystem.Api/Services/TicketService.cs`
- Implement the class declaration inheriting from `ITicketService`
- Add constructor with DI parameters for `AppDbContext`, configuration (`IOptions<TicketWorkflowConfig>`), and logging (`ILogger`)
- Provide stub method bodies (throwing `NotImplementedException`) for all interface methods
- Add required using directives for models, DTOs, EF Core, and configuration
- Verify the project builds successfully with zero compilation errors

**Out of Scope:**
- Implementing actual business logic in any method (covered by PH6-T03 through PH6-T12)
- Adding validation, transaction management, or circular dependency detection
- Registering the service in DI container (covered by PH6-T13)
- Writing unit tests

## Implementation Steps

### Phase 1: Create TicketService File and Class Declaration

- Step 1. Create the file `SimpleTicketSystem.Api/Services/TicketService.cs`. This file will reside alongside [`ITicketService.cs`](SimpleTicketSystem.Api/Services/ITicketService.cs) in the Services directory, keeping interface and implementation co-located per Clean Architecture conventions from SDS section 2.

```csharp
namespace SimpleTicketSystem.Api.Services;
```

This places the class in `SimpleTicketSystem.Api.Services`, matching the namespace of [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The file will use implicit usings from .NET 10, so common namespaces like `System.Threading.Tasks` and `System.Collections.Generic` are available without explicit imports.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Add Required Using Directives

- Step 2. At the top of `SimpleTicketSystem.Api/Services/TicketService.cs`, add using directives required to reference types used throughout the service implementation:

```csharp
using Microsoft.EntityFrameworkCore;
using SimpleTicketSystem.Api.Dtos;
using SimpleTicketSystem.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
```

These imports are needed for:
- `Microsoft.EntityFrameworkCore` — EF Core extension methods like `AddAsync`, `FindAsync`, `SaveChangesAsync`
- `SimpleTicketSystem.Api.Dtos` — DTO types ([`CreateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs), [`UpdateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs), [`TicketDetailDto`](SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs), [`SummaryTicketDto`](SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs))
- `SimpleTicketSystem.Api.Models` — Domain entities ([`Ticket`](SimpleTicketSystem.Api/Models/Ticket.cs), [`Step`](SimpleTicketSystem.Api/Models/Step.cs), [`TicketDependency`](SimpleTicketSystem.Api/Models/TicketDependency.cs))
- `Microsoft.Extensions.Options` — For reading configuration via `IOptions<TicketWorkflowConfig>` (defined in PH5-T02)
- `Microsoft.Extensions.Configuration` — Fallback for direct config access if needed

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Define Class Declaration with Interface Implementation

- Step 3. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the class declaration implementing [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs):

```csharp
public class TicketService : ITicketService
{
    // Fields, constructor, and methods follow
}
```

This establishes `TicketService` as a concrete implementation of the interface contract. The class is declared `public` so it can be registered in the DI container by Program.cs (PH6-T13).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Private Field Declarations for Dependencies

- Step 4. Inside the `TicketService` class body, declare private readonly fields to hold injected dependencies:

```csharp
private readonly AppDbContext _context;
private readonly TicketWorkflowConfig _workflowConfig;
private readonly ILogger<TicketService> _logger;
```

These fields store the core dependencies needed by all service methods:
- `_context` — EF Core DbContext for database operations (configured in PH4-T08)
- `_workflowConfig` — Config-driven status workflow rules loaded via `IOptions<TicketWorkflowConfig>` from appsettings.json (registered in PH5-T03)
- `_logger` — Structured logger for OpenTelemetry integration (from ServiceDefaults, configured in PH2-T01)

Using private readonly fields follows C# best practices for DI-stored dependencies that are set once at construction and never reassigned.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, best-practices-aspnet-core-telemetry

### Phase 5: Implement Constructor with DI Parameters

- Step 5. Add the constructor to `SimpleTicketSystem.Api/Services/TicketService.cs` that accepts and assigns all required dependencies:

```csharp
public TicketService(
    AppDbContext context,
    IOptions<TicketWorkflowConfig> workflowConfig,
    ILogger<TicketService> logger)
{
    _context = context;
    _workflowConfig = workflowConfig.Value;
    _logger = logger;
}
```

This constructor signature enables ASP.NET Core DI to automatically resolve and inject the dependencies:
- `AppDbContext` — Registered in Program.cs via PH4-T08 with SQLite connection string, retry policy, and WAL mode
- `IOptions<TicketWorkflowConfig>` — Registered in Program.cs via PH5-T03; accessing `.Value` retrieves the bound configuration object
- `ILogger<TicketService>` — Automatically provided by ASP.NET Core logging infrastructure

The constructor assigns `_workflowConfig = workflowConfig.Value` to extract the strongly-typed config from the Options wrapper, avoiding repeated `.Value` access throughout the service methods.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Add Stub for CreateTicketAsync

- Step 6. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `CreateTicketAsync`:

```csharp
public Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto request, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract from [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The actual implementation including validation, step insertion, dependency checking, and circular dependency detection will be added by PH6-T03 through PH6-T05.

- Relevant Skills: csharp-code-style

### Phase 7: Add Stub for UpdateTicketAsync

- Step 7. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `UpdateTicketAsync`:

```csharp
public Task<TicketDetailDto> UpdateTicketAsync(int id, UpdateTicketRequestDto request, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual partial-update logic including step replacement and dependency validation will be added by PH6-T06 through PH6-T07.

- Relevant Skills: csharp-code-style

### Phase 8: Add Stub for DeleteTicketAsync

- Step 8. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `DeleteTicketAsync`:

```csharp
public Task<bool> DeleteTicketAsync(int id, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual implementation including dependent ticket checking will be added by PH6-T08.

- Relevant Skills: csharp-code-style

### Phase 9: Add Stub for GetByIdAsync

- Step 9. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `GetByIdAsync`:

```csharp
public Task<TicketDetailDto?> GetByIdAsync(int id, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual query logic with step inclusion and DTO projection will be added by subsequent tickets as needed (used directly by PH7-T04 and PH8-T05).

- Relevant Skills: csharp-code-style

### Phase 10: Add Stub for GetAllAsync

- Step 10. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `GetAllAsync`:

```csharp
public Task<SummaryTicketDto[]> GetAllAsync(string? status = null, string? search = null, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual query logic with optional filtering and DTO projection will be added by PH6-T10.

- Relevant Skills: csharp-code-style

### Phase 11: Add Stub for SearchAsync

- Step 11. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `SearchAsync`:

```csharp
public Task<SummaryTicketDto[]> SearchAsync(string query, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual case-insensitive substring search logic will be added by PH6-T11.

- Relevant Skills: csharp-code-style

### Phase 12: Add Stub for ChangeStatusAsync

- Step 13. In `SimpleTicketSystem.Api/Services/TicketService.cs`, add the stub implementation of `ChangeStatusAsync`:

```csharp
public Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus, CancellationToken ct = default)
{
    throw new NotImplementedException();
}
```

This stub satisfies the interface contract. The actual config-driven status transition validation logic will be added by PH6-T09.

- Relevant Skills: csharp-code-style

### Phase 13: Build and Verify Compilation

- Step 14. Build the Api project to verify the TicketService class compiles cleanly with zero errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

Confirm that:
- The build succeeds with zero compilation errors
- All using directives resolve correctly (no missing type references)
- The constructor signature matches DI expectations
- All interface methods are implemented (even as stubs)
- No warnings related to unused imports or unreachable code (stubs throwing `NotImplementedException` are expected and acceptable at this stage)

If the build fails, check:
- That all using directives match the actual namespace of referenced types
- That DTO type names exactly match those defined in Phase 3 (e.g., [`CreateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs))
- That `AppDbContext` exists and is accessible (should be created by PH4-T02)
- That `TicketWorkflowConfig` exists from the configuration model classes (PH5-T02)

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- **Build Verification:** Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The TicketService class must compile cleanly with all interface methods implemented as stubs.
- **File Inspection:** Verify that `SimpleTicketSystem.Api/Services/TicketService.cs` exists and contains: (a) the correct namespace, (b) all required using directives, (c) private readonly fields for `_context`, `_workflowConfig`, `_logger`, (d) a constructor accepting three DI parameters, (e) seven stub methods matching [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs) signatures.
- **Interface Compliance:** Confirm that `TicketService` fully implements `ITicketService` by checking that no compiler warnings about unimplemented interface members appear during build.

## Depends On
PH6-T01 (ITicketService interface defined), PH4-T02 (AppDbContext created), PH5-T02 (Configuration model classes defined)

## References
- [System Design Specification - Service Layer](system_design_specification.md#3-building-blocks) — Module responsibilities and business rules for the service layer
- [Implementation Plan - Phase 6](implementation_plan.md#phase-6-service-layer-implementation) — Full phase context including all PH6 tickets
- [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs) — Interface contract that TicketService must implement
- [`AppDbContext`](SimpleTicketSystem.Api/) — EF Core DbContext for data access (created in PH4-T02)
- [`CreateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs) — Request DTO used by CreateTicketAsync
- Consideration: The service class is intentionally kept as a skeleton here. Full business logic will be layered in incrementally by subsequent tickets to keep each change small, testable, and independently reviewable.
- Evaluation: Using `IOptions<TicketWorkflowConfig>` rather than raw `IConfiguration` provides strongly-typed config access with compile-time safety for status workflow rules.

## Technology
C#, .NET 10, ASP.NET Core, Entity Framework Core, SQLite, Dependency Injection, Options Pattern, Azure Aspire
