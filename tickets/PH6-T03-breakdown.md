# Implement CreateTicketAsync - Basic Flow

## Ticket ID
PH6-T03

## Ticket Title
Implement `CreateTicketAsync` in `TicketService` — Insert New Ticket with Steps, Set Audit Timestamps, Validate Input, and Persist via EF Core

## Description & Scope

Implement the core ticket creation logic inside [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) by replacing the `NotImplementedException` stub for `CreateTicketAsync` (from PH6-T02) with a working implementation. This method will:

1. Validate that `Name` is required and non-empty
2. Validate that all step `Content` values are non-null and non-empty strings
3. Map the incoming [`CreateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs) to a [`Ticket`](SimpleTicketSystem.Api/Models/Ticket.cs) entity with child steps
4. Set the default status from configuration when not provided
5. Auto-set `CreatedAt` and `UpdatedAt` audit timestamps
6. Insert the ticket and its steps into SQLite via EF Core's [`AppDbContext`](SimpleTicketSystem.Api/Data/AppDbContext.cs)
7. Return a populated [`TicketDetailDto`](SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs) with the assigned ID

This is the **basic flow** — dependency validation (PH6-T04) and circular dependency detection (PH6-T05) are explicitly deferred to subsequent tickets.

**In Scope:**
- Replace stub body of `CreateTicketAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Input validation for Name and Step Content fields
- DTO-to-entity mapping with step creation
- EF Core insert + SaveChangesAsync call
- Entity-to-DTO projection returning `TicketDetailDto`

**Out of Scope:**
- Dependency ID validation (covered by PH6-T04)
- Circular dependency detection via graph traversal (covered by PH6-T05)
- Transaction wrapping for atomicity (added in PH6-T05)
- Unit tests (can be added alongside implementation but are not the primary deliverable)

## Implementation Steps

### Phase 1: Add Validation Logic for Name and Step Content

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), inside the `CreateTicketAsync` method body, add validation at the top to reject invalid input before any database operations. Remove the existing `throw new NotImplementedException()` stub.

```csharp
public async Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto request, CancellationToken ct = default)
{
    // Validate Name is required and non-empty
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        throw new InvalidOperationException("Name is required and cannot be empty.");
    }

    // Validate step content: reject null or empty Content in any step
    var allSteps = request.ImplementationSteps?.Cast<StepInputDto>()
        .Concat(request.ValidationSteps ?? Enumerable.Empty<StepInputDto>())
        .ToList() ?? new List<StepInputDto>();

    foreach (var step in allSteps)
    {
        if (string.IsNullOrWhiteSpace(step.Content))
        {
            throw new InvalidOperationException("Step content cannot be null or empty.");
        }
    }

    // Ticket creation logic follows...
}
```

This validation enforces the business rules from SDS section 11: Name is mandatory, and step Content must not be null or an empty string. Throwing `InvalidOperationException` provides a clear error that can be caught by the API layer (PH7-T08) and mapped to ProblemDetails responses.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Determine Status with Default from Configuration

- Step 2. After validation in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), determine the ticket status — use the provided value if present, otherwise fall back to `_workflowConfig.DefaultStatus` loaded from appsettings.json via `IOptions<TicketWorkflowConfig>` (registered in PH5-T03).

```csharp
var status = !string.IsNullOrWhiteSpace(request.Status) ? request.Status : _workflowConfig.DefaultStatus;
```

This ensures every new ticket gets a valid status. The default value ("Draft") is loaded from the TicketWorkflow configuration section defined in SDS section 10.3, making it configurable without recompilation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Map DTO to Ticket Entity with Steps

- Step 3. Create a new [`Ticket`](SimpleTicketSystem.Api/Models/Ticket.cs) entity instance and populate its properties from the request DTO, including child step collections. Add this code after status determination in `CreateTicketAsync`:

```csharp
var ticket = new Ticket
{
    Status = status,
    Name = request.Name,
    Description = request.Description,
    ImplementationSteps = request.ImplementationSteps?
        .Select(s => new Step { Content = s.Content, RequiredSkills = s.RequiredSkills })
        .ToList() ?? new List<Step>(),
    ValidationSteps = request.ValidationSteps?
        .Select(s => new Step { Content = s.Content, RequiredSkills = s.RequiredSkills })
        .ToList() ?? new List<Step>(),
};
```

Key mapping details:
- `ImplementationSteps` and `ValidationSteps` are mapped from [`StepInputDto`](SimpleTicketSystem.Api/Dtos/StepInputDto.cs) to [`Step`](SimpleTicketSystem.Api/Models/Step.cs) entities using LINQ `.Select()`
- Null coalescing (`?? new List<Step>()`) ensures empty arrays (not null references) when steps are not provided, preventing EF Core mapping exceptions per SDS section 8.2 notes
- The `Id` property is auto-generated by SQLite AUTOINCREMENT and will be populated after SaveChangesAsync

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Set Audit Timestamps

- Step 4. Set the `CreatedAt` and `UpdatedAt` fields on the ticket entity before saving. Add this code in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) after entity construction:

```csharp
var now = DateTimeOffset.UtcNow;
ticket.CreatedAt = now;
ticket.UpdatedAt = now;
```

Both timestamps are set to the current UTC time on creation. Per SDS section 3, `CreatedAt` is auto-set once on creation and never modified, while `UpdatedAt` must be refreshed on every modification (including this initial insert). Using `DateTimeOffset.UtcNow` ensures consistent timezone handling across deployments.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Add Ticket to DbContext and Save Changes

- Step 5. Insert the ticket entity into EF Core's change tracker and persist to the database. Add this code in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs):

```csharp
_context.Tickets.Add(ticket);
await _context.SaveChangesAsync(ct);
```

EF Core will cascade-insert the child step entities automatically because `ImplementationSteps` and `ValidationSteps` are configured with cascade delete (PH4-T04). The SQLite connection uses WAL mode for concurrent read performance. The retry policy from ServiceDefaults (PH2-T04) handles "database locked" transient errors with exponential backoff + jitter.

After SaveChangesAsync, the `ticket.Id` property is populated with the auto-generated integer primary key from SQLite.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Map Ticket Entity to TicketDetailDto for Return Value

- Step 7. Project the saved ticket entity (now with an assigned Id) back into a [`TicketDetailDto`](SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs) and return it. Add this code at the end of `CreateTicketAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs):

```csharp
return new TicketDetailDto
{
    Id = ticket.Id,
    Status = ticket.Status,
    Name = ticket.Name,
    Description = ticket.Description,
    ImplementationSteps = ticket.ImplementationSteps.Select(s => new StepDetailDto
    {
        Id = s.Id,
        Content = s.Content,
        RequiredSkills = s.RequiredSkills
    }).ToList(),
    ValidationSteps = ticket.ValidationSteps.Select(s => new StepDetailDto
    {
        Id = s.Id,
        Content = s.Content,
        RequiredSkills = s.RequiredSkills
    }).ToList(),
    DependsOnIds = new List<int>(), // Empty for basic flow; populated by PH6-T04
    CreatedAt = ticket.CreatedAt,
    UpdatedAt = ticket.UpdatedAt
};
```

This projection maps the domain entity to the response DTO shape defined in SDS section 6.1 (POST /api/tickets returns full ticket with steps and audit timestamps). The `DependsOnIds` field is set to an empty list since dependency handling is deferred to PH6-T04. Step IDs are populated after SaveChanges because SQLite auto-generates them via AUTOINCREMENT.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors — the updated `CreateTicketAsync` method must compile cleanly against the existing interface contract from [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs).
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm: (a) the `NotImplementedException` stub is removed, (b) validation for Name and step Content is present at method entry, (c) entity mapping creates a Ticket with populated steps, (d) SaveChangesAsync is called, (e) return value is a properly constructed TicketDetailDto.
- Verification Step 3. If PH6-T13 (DI registration) has been completed, start the API and send a POST request to `/api/tickets` with valid JSON body containing Name and at least one step — verify the response returns HTTP 201 with a complete ticket object including assigned Id, CreatedAt, UpdatedAt, and step details.
- Verification Step 4. Test validation rejection: send a POST request with an empty or missing Name — confirm the method throws `InvalidOperationException` with appropriate message. Similarly test with a step having empty Content.

## Depends On
PH6-T02 (TicketService skeleton with stub methods), PH5-T03 (Configuration registration for TicketWorkflowConfig)

## References
- [SDS Section 4.1 - Ticket Entity](system_design_specification.md#41-ticket-entity) — Property definitions, constraints, and relationships
- [SDS Section 6.1 - POST /api/tickets](system_design_specification.md#61-ticket-crud-operations) — Request/response shape for ticket creation endpoint
- [SDS Section 8.2 - EF Core Configuration Note](system_design_specification.md#82-schema-design) — Empty arrays (not null) for step collections; Content rejects both null and empty strings
- [SDS Section 3 - Service Layer Business Rules](system_design_specification.md#3-building-blocks) — Robust DependsOn parsing, null/empty step handling, transaction management notes

- Consideration: This ticket implements the basic flow without dependency validation. PH6-T04 will extend this method to validate `DependsOnIds` reference existing tickets. The current implementation intentionally does not create TicketDependency entities yet.
- Consideration: Error handling uses `InvalidOperationException` which will be caught by the global ProblemDetails error handler (PH7-T08). This avoids coupling the service layer to HTTP-specific types like `ProblemDetails`.
- Evaluation: Using LINQ `.Select()` for step mapping keeps the code concise and readable compared to manual loops. The null-coalescing pattern (`?? new List<Step>()`) is critical per SDS requirements to prevent EF Core runtime exceptions when steps are not provided.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Azure Aspire
