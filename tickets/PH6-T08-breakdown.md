# Implement DeleteTicketAsync - Dependent Check

## Ticket ID
PH6-T08

## Ticket Title
Implement `DeleteTicketAsync` in `TicketService` with Reverse Dependency Lookup that Rejects Deletion When Other Tickets Depend on the Target Ticket

## Description & Scope

Implement the `DeleteTicketAsync` method in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to delete a ticket by ID after first checking for reverse dependency references. This method will:

1. Look up the target ticket by ID from `_context.Tickets`
2. Query `TicketDependencies` for any records where the target ticket is the `TargetTicketId` (i.e., other tickets depend on it)
3. If dependents exist, reject the deletion with an `InvalidOperationException` listing the dependent ticket IDs
4. If no dependents exist, remove the ticket entity and call `SaveChangesAsync`, relying on EF Core cascade delete to remove associated steps and dependency records

This ticket bridges PH6-T07 (update with circular check) and PH6-T09 (status change). The core safety mechanism is preventing orphaned dependencies — deleting a ticket that others depend on would leave dangling references in the `TicketDependencies` junction table. While SQLite has `ON DELETE CASCADE` at the database level, we enforce this business rule explicitly in the service layer for clear error messages and controlled failure behavior per SDS section 14.

**In Scope:**
- Implement `DeleteTicketAsync(int ticketId, CancellationToken ct = default)` returning `bool` (success indicator) or throwing on failure in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Query `_context.Tickets` to verify the target ticket exists; throw if not found
- Query `_context.TicketDependencies.Where(d => d.TargetTicketId == ticketId)` for reverse dependency references
- On dependents found, throw `InvalidOperationException` with descriptive message listing dependent ticket IDs
- On no dependents, remove the ticket via `_context.Tickets.Remove(ticket)` and call `SaveChangesAsync`
- Rely on EF Core cascade delete configuration (from PH4-T04) to automatically delete associated steps and dependency records

**Out of Scope:**
- Manual deletion of step entities or dependency records (handled by EF Core cascade delete configured in PH4-T04)
- DELETE API endpoint implementation (covered by PH7-T07)
- MCP DeleteTicket tool implementation (covered by PH8-T08)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Implement DeleteTicketAsync - Ticket Lookup and Existence Check

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add the `DeleteTicketAsync` method implementing the signature declared in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). First, query for the target ticket by ID and verify it exists:

```csharp
public async Task<bool> DeleteTicketAsync(int ticketId, CancellationToken ct = default)
{
    // Find the ticket to delete
    var ticket = await _context.Tickets
        .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

    if (ticket == null)
    {
        throw new KeyNotFoundException($"Ticket with ID {ticketId} not found.");
    }

    // --- Dependent check continues in next step ---

    return true;
}
```

This initial lookup uses `FirstOrDefaultAsync` for efficient single-entity retrieval. If the ticket does not exist, a `KeyNotFoundException` is thrown — this will be caught by the global ProblemDetails error handler (PH7-T08) and mapped to a 404 Not Found response per SDS section 14. The method returns `bool` as a success indicator: `true` on successful deletion, and throws an exception on failure conditions.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement Reverse Dependency Lookup (Dependent Check)

- Step 2. Inside [`TicketService.DeleteTicketAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), after confirming the ticket exists, query `TicketDependencies` for reverse references — i.e., records where the target ticket is the `TargetTicketId`, meaning other tickets depend on it. Add this code block between the existence check and the deletion:

```csharp
// Check if any other tickets depend on this one (reverse dependency lookup)
var dependentTickets = await _context.TicketDependencies
    .Where(d => d.TargetTicketId == ticketId)
    .Select(d => d.SourceTicketId)
    .Distinct()
    .ToListAsync(ct);

if (dependentTickets.Count > 0)
{
    throw new InvalidOperationException(
        $"Cannot delete ticket {ticketId}. The following tickets depend on it: " +
        $"{string.Join(", ", dependentTickets.OrderBy(id => id))}");
}
```

This query selects only the `SourceTicketId` values (the IDs of tickets that depend on the target), avoiding loading full entity objects. `.Distinct()` ensures each dependent ticket ID appears once even if multiple dependency edges exist. The dependent IDs are sorted for consistent, readable error messages. If any dependents are found, an `InvalidOperationException` is thrown with a descriptive message listing all dependent ticket IDs in ascending order. This exception will be caught by the global ProblemDetails handler (PH7-T08) and mapped to a 400 Bad Request response per SDS section 14.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Perform Ticket Deletion with Cascade Delete

- Step 3. After confirming no dependents exist, remove the ticket entity from the context and persist the change. EF Core will automatically cascade-delete associated steps (via `ON DELETE CASCADE` configured in PH4-T04) and dependency records. Add this code at the end of [`TicketService.DeleteTicketAsync`](SimpleTicketSystem.Api/Services/TicketService.cs):

```csharp
// No dependents — safe to delete
_context.Tickets.Remove(ticket);
await _context.SaveChangesAsync(ct);

return true;
```

Calling `_context.Tickets.Remove(ticket)` marks the entity for deletion. EF Core's cascade delete configuration (set up in PH4-T04 via fluent API) ensures that:
- All `Step` records with `TicketId == ticket.Id` are deleted (both ImplementationSteps and ValidationSteps via TPH mapping)
- All `TicketDependency` records where `SourceTicketId == ticket.Id` or `TargetTicketId == ticket.Id` are deleted

This cascade behavior is configured at the EF Core model level, not in application code. The `SaveChangesAsync` call commits all deletions atomically at the database level via SQLite's implicit transaction. No explicit transaction wrapping is needed here since a single `SaveChangesAsync` call is already atomic.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Update ITicketService Interface Declaration

- Step 4. Verify that the `DeleteTicketAsync` method signature exists in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs) as declared in PH6-T01. The interface should include:

```csharp
Task<bool> DeleteTicketAsync(int ticketId, CancellationToken ct = default);
```

If this declaration was already added during PH6-T01 (interface definition), no changes are needed. If the skeleton implementation from PH6-T02 included a placeholder body like `throw new NotImplementedException()`, replace it with the complete implementation from Steps 1-3 above. This step ensures interface compliance and that the method is callable from controllers and MCP tools.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm `DeleteTicketAsync` contains: (a) ticket existence check with `KeyNotFoundException`, (b) reverse dependency query on `TicketDependencies`, (c) `InvalidOperationException` when dependents exist, and (d) `_context.Tickets.Remove(ticket)` followed by `SaveChangesAsync`
- Verification Step 3. Start the API via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and test the DELETE endpoint: create two tickets where Ticket B depends on Ticket A, then attempt to delete Ticket A — expect a 400 response with dependent ticket IDs in the error message
- Verification Step 4. Delete an independent ticket (one with no dependents) and verify it returns 204 No Content; confirm associated steps are cascade-deleted by querying the database or attempting to re-fetch the deleted ticket (should return 404)

## Depends On
PH6-T07 (UpdateTicketAsync with dependency validation + circular check — establishes the service layer patterns for dependency queries and transaction handling used here)

## References
- [System Design Specification - Service Layer](system_design_specification.md#l63) - Business rule: "Cannot delete tickets with dependents"
- [System Design Specification - DELETE Endpoint](system_design_specification.md#l281) - DELETE /api/tickets/{id} returns 400 if dependents exist, 204 on success
- [System Design Specification - Error Responses](system_design_specification.md#l591) - Successful DELETE returns 204 No Content; ticket not found returns 404 ProblemDetails
- Consideration: EF Core cascade delete (configured in PH4-T04) handles step and dependency cleanup automatically, but we enforce the dependent check at the service layer for explicit error messages rather than relying on database-level foreign key violations which produce generic errors
- Evaluation: Using `FirstOrDefaultAsync` + separate dependency query is preferred over a single complex LINQ join because it provides clearer separation of concerns and more specific error messages for each failure condition (not found vs dependents exist)

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite
