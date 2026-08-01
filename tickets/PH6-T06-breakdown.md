# Implement UpdateTicketAsync - Partial Update Flow

## Ticket ID
PH6-T06

## Ticket Title
Implement `UpdateTicketAsync` in `TicketService` — Apply Only Provided Fields from DTO, Replace Step Collections, and Refresh UpdatedAt Timestamp

## Description & Scope

Implement the partial update logic inside [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) by replacing the `NotImplementedException` stub for `UpdateTicketAsync` (from PH6-T02) with a working implementation. This method will:

1. Accept an `id` parameter and [`UpdateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs) containing optional fields
2. Load the existing ticket from the database via EF Core
3. Apply only the non-null fields from the DTO — leaving unspecified fields unchanged (partial update semantics)
4. Replace step collections entirely when provided (ImplementationSteps and ValidationSteps)
5. Refresh the `UpdatedAt` audit timestamp on every modification
6. Persist changes to SQLite via EF Core's [`AppDbContext`](SimpleTicketSystem.Api/Data/AppDbContext.cs)
7. Return a populated [`TicketDetailDto`](SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs) with updated data

This ticket follows PH6-T05 (circular dependency detection on create). Dependency validation and circular check for updates are deferred to PH6-T07, which will extend this method with the same graph traversal logic adapted for the update scenario.

**In Scope:**
- Replace stub body of `UpdateTicketAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Load existing ticket by ID; return null or throw if not found
- Partial field application: only overwrite non-null DTO fields
- Step collection replacement when provided (delete old steps, insert new ones)
- Refresh `UpdatedAt` timestamp on every successful modification
- EF Core SaveChangesAsync call for persistence
- Entity-to-DTO projection returning `TicketDetailDto`

**Out of Scope:**
- Dependency ID validation on update (covered by PH6-T07)
- Circular dependency detection on update (covered by PH6-T07)
- Delete existing TicketDependency records before inserting new ones (covered by PH6-T07)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Load Existing Ticket and Validate Existence

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), inside the `UpdateTicketAsync` method body, add logic to load the existing ticket by ID from the database. Remove the existing `throw new NotImplementedException()` stub. Add this code at the top of the method:

```csharp
public async Task<TicketDetailDto?> UpdateTicketAsync(int id, UpdateTicketRequestDto request, CancellationToken ct = default)
{
    // Load existing ticket; return null if not found
    var ticket = await _context.Tickets
        .Include(t => t.ImplementationSteps)
        .Include(t => t.ValidationSteps)
        .FirstOrDefaultAsync(t => t.Id == id, ct);

    if (ticket == null)
    {
        return null;
    }
```

This loads the ticket with its step collections eagerly included via `.Include()`, ensuring we have full access to the current state for partial updates. If no ticket exists at the given ID, we return `null` — the API layer (PH7-T06) will map this to a 404 ProblemDetails response per SDS section 14.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Apply Partial Field Updates

- Step 2. After loading the ticket in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), apply only the non-null fields from the request DTO to the existing entity. Add this code after the existence check:

```csharp
    // Apply partial updates: only overwrite non-null fields
    if (!string.IsNullOrWhiteSpace(request.Name))
    {
        ticket.Name = request.Name;
    }

    if (request.Description != null)
    {
        ticket.Description = request.Description;
    }

    if (!string.IsNullOrWhiteSpace(request.Status))
    {
        // Validate status is in the list of valid statuses from configuration
        if (!_workflowConfig.ValidStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Invalid status '{request.Status}'. Valid statuses: {string.Join(", ", _workflowConfig.ValidStatuses)}.");
        }

        ticket.Status = request.Status;
    }
```

This implements the partial update semantics documented in SDS section 6.1 (PUT /api/tickets/{id}). Each field is checked for null/empty before overwriting:
- `Name`: Only updated if non-null and non-whitespace, preventing accidental clearing of a required field
- `Description`: Updated when explicitly provided (including setting to null to clear it)
- `Status`: Only updated if non-null and non-whitespace; additionally validated against the configured valid statuses list from `_workflowConfig` loaded via `IOptions<TicketWorkflowConfig>`

Note: Status transition validation (current → new status is allowed per config-driven workflow) is deferred to PH6-T09 (`ChangeStatusAsync`). This update method validates that the status value itself is recognized, but does not enforce transition rules here. The API layer may call `ChangeStatusAsync` separately for explicit status changes.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Replace Step Collections When Provided

- Step 3. After partial field updates in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), handle step collection replacement. When the request provides new steps (ImplementationSteps or ValidationSteps), replace the existing collections entirely. Add this code after the field update block:

```csharp
    // Replace implementation steps when provided
    if (request.ImplementationSteps != null && request.ImplementationSteps.Any())
    {
        // Validate step content before replacing
        foreach (var step in request.ImplementationSteps)
        {
            if (string.IsNullOrWhiteSpace(step.Content))
            {
                throw new InvalidOperationException("Step content cannot be null or empty.");
            }
        }

        // Clear existing implementation steps
        ticket.ImplementationSteps.Clear();

        // Add new implementation steps
        foreach (var stepDto in request.ImplementationSteps)
        {
            ticket.ImplementationSteps.Add(new Step
            {
                Content = stepDto.Content,
                RequiredSkills = stepDto.RequiredSkills
            });
        }
    }

    // Replace validation steps when provided
    if (request.ValidationSteps != null && request.ValidationSteps.Any())
    {
        // Validate step content before replacing
        foreach (var step in request.ValidationSteps)
        {
            if (string.IsNullOrWhiteSpace(step.Content))
            {
                throw new InvalidOperationException("Step content cannot be null or empty.");
            }
        }

        // Clear existing validation steps
        ticket.ValidationSteps.Clear();

        // Add new validation steps
        foreach (var stepDto in request.ValidationSteps)
        {
            ticket.ValidationSteps.Add(new Step
            {
                Content = stepDto.Content,
                RequiredSkills = stepDto.RequiredSkills
            });
        }
    }
```

Key implementation details:
- Steps are validated before replacement to prevent partial corruption (null/empty content rejected)
- `.Clear()` removes existing steps from the collection; EF Core tracks these as deletions due to cascade delete configuration (PH4-T04)
- New step entities are added to the tracked collection; EF Core will insert them on SaveChangesAsync
- Step IDs are auto-generated by SQLite AUTOINCREMENT and populated after SaveChangesAsync
- When steps are not provided in the request (`null` or empty), existing steps remain unchanged

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Refresh UpdatedAt Timestamp and Persist Changes

- Step 4. Update the `UpdatedAt` timestamp to reflect this modification, then persist all changes to the database. Add this code in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) after step replacement logic:

```csharp
    // Refresh UpdatedAt timestamp on every modification
    ticket.UpdatedAt = DateTimeOffset.UtcNow;

    // Persist changes
    await _context.SaveChangesAsync(ct);
```

The `UpdatedAt` field is refreshed unconditionally on every update call, per SDS section 3 business rules. This provides an audit trail of when the ticket was last modified. Using `DateTimeOffset.UtcNow` ensures consistent timezone handling across deployments. The single SaveChangesAsync call persists all tracked changes: field modifications, step deletions (from `.Clear()`), and step insertions (from `.Add()`).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Map Updated Ticket to TicketDetailDto for Return Value

- Step 5. Project the updated ticket entity back into a [`TicketDetailDto`](SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs) and return it. Add this code at the end of `UpdateTicketAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs):

```csharp
    // Load current dependencies for the response DTO
    var dependsOnIds = await _context.TicketDependencies
        .Where(d => d.SourceTicketId == ticket.Id)
        .Select(d => d.TargetTicketId)
        .ToListAsync(ct);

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
        DependsOnIds = dependsOnIds,
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };
}
```

This projection maps the updated domain entity to the response DTO shape defined in SDS section 6.1. Key details:
- Step IDs are populated after SaveChanges because SQLite auto-generates them via AUTOINCREMENT for newly inserted steps
- `DependsOnIds` is loaded from the TicketDependencies junction table, reflecting current dependencies (which may be updated by PH6-T07)
- `CreatedAt` remains unchanged; only `UpdatedAt` reflects this modification
- The closing brace completes the method body

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors — the updated `UpdateTicketAsync` method must compile cleanly against the existing interface contract from [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs).
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm: (a) the `NotImplementedException` stub is removed, (b) ticket loading with `.Include()` for steps is present, (c) partial field updates only overwrite non-null values, (d) step collections are replaced via Clear/Add pattern when provided, (e) UpdatedAt is refreshed, (f) SaveChangesAsync is called, (g) return value is a properly constructed TicketDetailDto.
- Verification Step 3. If PH6-T13 (DI registration) and PH7-T06 (PUT endpoint) have been completed, start the API and send a PUT request to `/api/tickets/1` with only `Name` provided — verify that Name is updated but Description, Steps, and other fields remain unchanged in the response.
- Verification Step 4. Send a PUT request with new ImplementationSteps — verify old steps are replaced (deleted from DB) and new steps have fresh auto-generated IDs reflected in the response DTO.
- Verification Step 5. Verify that UpdatedAt changes on each update call while CreatedAt remains constant.

## Depends On
PH6-T05 (Circular dependency detection wrapping CreateTicketAsync), PH4-T04 (Ticket relationship configuration with cascade delete and junction table)

## References
- [SDS Section 4.1 - Ticket Entity](system_design_specification.md#41-ticket-entity) — Property definitions, constraints, and relationships
- [SDS Section 6.1 - PUT /api/tickets/{id}](system_design_specification.md#61-ticket-crud-operations) — Partial update semantics documented in API specification; omitted fields remain unchanged
- [SDS Section 8.2 - Schema Design](system_design_specification.md#82-schema-design) — Cascade delete on steps ensures old step records are cleaned up when collections are replaced
- [SDS Section 3 - Service Layer Business Rules](system_design_specification.md#3-building-blocks) — UpdatedAt must be refreshed on every modification; step Content rejects null and empty strings

- Consideration: This ticket does not handle dependency updates. PH6-T07 will extend this method to validate new DependsOnIds, delete old TicketDependency records, insert new ones, and run circular dependency detection within a transaction boundary adapted for the update scenario.
- Consideration: Step replacement uses `.Clear()` followed by `.Add()`. EF Core tracks these as deletions (via cascade delete) and insertions respectively. This is intentional — partial step updates are not supported; steps are replaced wholesale when provided.
- Evaluation: Loading dependencies from TicketDependencies at the end of the method ensures the response DTO reflects current state, including any dependency changes that may have been applied by PH6-T07 in a future extension.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Azure Aspire
