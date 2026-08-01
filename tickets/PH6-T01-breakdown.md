# Define ITicketService Interface

## Ticket ID
PH6-T01

## Ticket Title
Define `ITicketService` Interface Declaring All Core Ticket CRUD and Query Operations for the Service Layer

## Description & Scope

Create the `ITicketService` interface in the `SimpleTicketSystem.Api/Services` directory that declares all method signatures required by both the REST API layer (Phase 7) and MCP Server tools (Phase 8). This interface defines the contract for ticket business logic operations including creation, reading, updating, deletion, searching, and status transitions.

**In Scope:**
- Create the `Services` directory under `SimpleTicketSystem.Api/` if it does not exist
- Define the `ITicketService` interface with all required method signatures
- Use appropriate return types (`Task<TicketDetailDto>`, `Task<SummaryTicketDto[]>`, etc.) matching the DTOs already defined in Phase 3
- Include `CancellationToken` parameters on all async methods for proper cancellation support
- Document each method with XML comments describing its purpose, parameters, and expected behavior

**Out of Scope:**
- Implementing the interface (covered by PH6-T02)
- Creating DTOs (already done in Phase 3 — PH3-T05 through PH3-T09)
- Registering the service in DI container (covered by PH6-T13)
- Adding business logic, validation, or transaction management (covered by subsequent PH6 tickets)

## Implementation Steps

### Phase 1: Create Services Directory and Interface File

- Step 1. Create the directory `SimpleTicketSystem.Api/Services/` to hold service layer code following the recommended project structure from SDS section 13. Run this command:

```bash
mkdir SimpleTicketSystem.Api\Services
```

This creates the folder where both `ITicketService.cs` and `TicketService.cs` will reside, keeping business logic co-located per Clean Architecture conventions.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

### Phase 2: Define Interface Declaration and Namespace

- Step 2. Create the file `SimpleTicketSystem.Api/Services/ITicketService.cs` with the namespace declaration matching the project structure. Add the following header:

```csharp
namespace SimpleTicketSystem.Api.Services;
```

This places the interface in the `SimpleTicketSystem.Api.Services` namespace, consistent with the project's naming convention (`SimpleTicketSystem.Api` root + subdirectory name). The file will use implicit usings from the project, so no additional `using System.Threading.Tasks;` or `using System.Collections.Generic;` directives are needed for .NET 10.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Declare CreateTicketAsync Method

- Step 3. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for ticket creation with XML documentation:

```csharp
/// <summary>
/// Creates a new ticket with the specified details, including steps and dependencies.
/// </summary>
/// <param name="request">The ticket creation request data.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>The created ticket with assigned ID and audit timestamps.</returns>
Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto request, CancellationToken ct = default);
```

This method accepts a `CreateTicketRequestDto` (defined in Phase 3) and returns the fully populated `TicketDetailDto` including the auto-generated Id, CreatedAt, and UpdatedAt fields. The implementation will validate Name is required, steps have non-null/non-empty Content, and dependency IDs reference existing tickets.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Declare UpdateTicketAsync Method

- Step 4. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for partial ticket updates with XML documentation:

```csharp
/// <summary>
/// Partially updates an existing ticket. Only provided fields are modified; omitted fields retain their existing values.
/// </summary>
/// <param name="id">The ID of the ticket to update.</param>
/// <param name="request">The partial update request data.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>The updated ticket with refreshed audit timestamps.</returns>
Task<TicketDetailDto> UpdateTicketAsync(int id, UpdateTicketRequestDto request, CancellationToken ct = default);
```

This method follows the partial update semantics documented in SDS section 11.4 — fields not provided in `UpdateTicketRequestDto` are NOT nullified. The implementation will also validate dependency changes and detect circular dependencies within a transaction boundary.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Declare DeleteTicketAsync Method

- Step 5. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for ticket deletion with XML documentation:

```csharp
/// <summary>
/// Deletes a ticket by ID. Rejects deletion if other tickets depend on this one.
/// </summary>
/// <param name="id">The ID of the ticket to delete.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>True if the ticket was deleted successfully, false if not found or has dependents.</returns>
Task<bool> DeleteTicketAsync(int id, CancellationToken ct = default);
```

The implementation will check `TicketDependencies` for reverse references before deleting. If other tickets depend on this one, deletion is blocked and returns `false`. Steps are cascade-deleted by EF Core configuration.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Declare GetByIdAsync Method

- Step 6. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for retrieving a single ticket with full details including steps and audit timestamps:

```csharp
/// <summary>
/// Retrieves full ticket details by ID, including all steps and audit timestamps.
/// </summary>
/// <param name="id">The ID of the ticket to retrieve.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>The full ticket detail, or null if not found.</returns>
Task<TicketDetailDto?> GetByIdAsync(int id, CancellationToken ct = default);
```

Returns `null` when no ticket exists with the given ID. The caller (controller or MCP tool) is responsible for translating this to a 404 ProblemDetails response.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 7: Declare GetAllAsync Method

- Step 7. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for listing all tickets with optional status filter and search term:

```csharp
/// <summary>
/// Retrieves a list of all tickets as summary data, optionally filtered by status or searched by keyword.
/// </summary>
/// <param name="status">Optional status filter.</param>
/// <param name="search">Optional case-insensitive substring search across Name and Description fields.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>Array of summary ticket data excluding step details.</returns>
Task<SummaryTicketDto[]> GetAllAsync(string? status = null, string? search = null, CancellationToken ct = default);
```

Returns lightweight `SummaryTicketDto` objects (no step details) to optimize payload size as specified in SDS section 4.4. Both `status` and `search` parameters are optional and can be combined for filtered searching. Search uses case-insensitive substring matching across Name and Description fields per SDS section 6.1.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 8: Declare SearchAsync Method

- Step 8. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for keyword-based ticket searching:

```csharp
/// <summary>
/// Searches for tickets by keyword across Name and Description fields using case-insensitive substring matching.
/// </summary>
/// <param name="query">The search term to match.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>Array of summary ticket data for matching tickets.</returns>
Task<SummaryTicketDto[]> SearchAsync(string query, CancellationToken ct = default);
```

This method is used by the MCP `search_for_ticket` tool. It returns summary data only (no step details) to optimize payload size for AI agents. The search scope covers both Name and Description fields with case-insensitive substring matching per SDS section 6.1.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 9: Declare ChangeStatusAsync Method

- Step 9. In `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the method signature for config-driven status transitions:

```csharp
/// <summary>
/// Changes the status of an existing ticket, validated against configured transition rules.
/// </summary>
/// <param name="id">The ID of the ticket to update.</param>
/// <param name="newStatus">The target status value.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>The updated ticket with new status and refreshed audit timestamps.</returns>
Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus, CancellationToken ct = default);
```

The implementation will load valid transitions from `TicketWorkflowConfig` (registered in PH5-T03) and validate that the current-to-new status transition is allowed. Invalid transitions (e.g., Completed to Draft) are rejected with a descriptive error. This method delegates all business rule validation — no rules are duplicated in callers like MCP tools or controllers.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 10: Add Using Directive for DTOs and Verify Build

- Step 10. At the top of `SimpleTicketSystem.Api/Services/ITicketService.cs`, add the using directive required to reference the DTO types used in method signatures:

```csharp
using SimpleTicketSystem.Api.Dtos;
```

This import is needed because `CreateTicketRequestDto`, `UpdateTicketRequestDto`, `TicketDetailDto`, and `SummaryTicketDto` all reside in the `SimpleTicketSystem.Api.Dtos` namespace. After adding this using directive, build the project to verify the interface compiles cleanly:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

Confirm zero compilation errors. The build will fail if any DTO type names are misspelled or if the using directive is missing.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Services/ITicketService.cs` and confirm it exists with namespace `SimpleTicketSystem.Api.Services`.
- Verification Step 2. Confirm the interface declares all seven required methods: `CreateTicketAsync`, `UpdateTicketAsync`, `DeleteTicketAsync`, `GetByIdAsync`, `GetAllAsync`, `SearchAsync`, and `ChangeStatusAsync`.
- Verification Step 3. Verify each method has a `CancellationToken` parameter with `ct = default` as the default value for optional cancellation support.
- Verification Step 4. Confirm return types match expected shapes: `Task<TicketDetailDto>` for create/update/changeStatus, `Task<TicketDetailDto?>` for getById (nullable), `Task<bool>` for delete, and `Task<SummaryTicketDto[]>` for getAll/search.
- Verification Step 5. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH5-T03 (Register Configuration in Program.cs — the service layer will consume `IOptions<TicketWorkflowConfig>` for status transition validation, which must be registered first)

## References
- [Microsoft Learn - Asynchronous programming](https://learn.microsoft.com/dotnet/csharp/programming-guide/concepts/async/) — Documentation for async method patterns including `Task<T>`, `CancellationToken`, and best practices for cancellation support.
- [System Design Specification - Section 3: Building Blocks (Service Layer)](system_design_specification.md#building-blocks) — Defines the responsibilities of the service layer including business logic, dependency validation, circular dependency detection, and transaction management.
- [System Design Specification - Section 6.1: API Endpoints](system_design_specification.md#ticket-crud-operations) — Specifies the REST endpoints that will consume these service methods, defining expected request/response shapes.
- [System Design Specification - Section 7: MCP Server Tools](system_design_specification.md#mcp-server-tools) — Defines the MCP tools that also delegate to this same service layer, ensuring both API and MCP share business logic.
- Consideration: The interface uses DTOs (not domain entities) as method parameters and return types. This enforces a clean separation between the service contract and data access layer, preventing EF Core entities from leaking into controllers or MCP tools.
- Consideration: All methods are `async` returning `Task<T>` to support non-blocking I/O operations against SQLite via EF Core. The `CancellationToken` parameter enables proper cancellation propagation from HTTP requests through to database operations.
- Evaluation: Using a single interface (`ITicketService`) rather than splitting into separate read/write interfaces keeps the service layer simple and aligned with the system's lightweight design philosophy. A CQRS split would add unnecessary complexity for this scale of application.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Interface-Based Design, Async/Await Pattern
