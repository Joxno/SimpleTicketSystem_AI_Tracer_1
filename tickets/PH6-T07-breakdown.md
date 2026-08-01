# Implement UpdateTicketAsync - Dependency Validation + Circular Check

## Ticket ID
PH6-T07

## Ticket Title
Extend `UpdateTicketAsync` in `TicketService` to Validate `DependsOnIds`, Detect Circular Dependencies via DFS Graph Traversal, and Atomically Replace Existing Dependencies within a Transaction Boundary

## Description & Scope

Extend the existing `UpdateTicketAsync` implementation (from PH6-T06) in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) with dependency validation and circular dependency detection logic adapted for the update scenario. This method will:

1. Validate that each ID in the incoming `DependsOnIds` list from [`UpdateTicketRequestDto`](SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs) references an existing ticket in the database
2. Remove all existing `TicketDependency` records for this ticket (replacing old dependencies with new ones)
3. Build a dependency graph including both existing edges and proposed new edges, then detect cycles via DFS traversal
4. On cycle detection, roll back the entire transaction atomically so no partial state is committed
5. Persist the new `TicketDependency` entities linking the ticket to its updated target dependencies

This ticket bridges PH6-T06 (partial update flow) and PH6-T08 (delete with dependent check). The key difference from create-time circular detection (PH6-T05) is that updates must account for existing dependency edges being removed before new ones are added — the graph changes mid-operation, so cycle detection must evaluate the *proposed final state* rather than just checking against an immutable existing graph.

**In Scope:**
- Add dependency ID existence validation inside `UpdateTicketAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Query existing tickets via `_context.Tickets` to verify each DependsOnId references a valid ticket
- Remove all existing `TicketDependency` records for the source ticket before inserting new ones
- Reuse the DFS cycle detection logic from PH6-T05 (`DetectCircularDependenciesAsync`) adapted for update semantics (proposed final graph state)
- Wrap the dependency replacement + circular check inside an atomic transaction using `IDbContextTransaction`
- Return appropriate error (`InvalidOperationException`) with descriptive message when validation fails or a cycle is detected

**Out of Scope:**
- Delete ticket operations (covered by PH6-T08)
- Status transition validation on update (handled inline in PH6-T06; full workflow enforcement via `ChangeStatusAsync` in PH6-T09)
- Robust DependsOn parsing edge cases like trailing commas and whitespace (covered by PH6-T12)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Add Dependency ID Existence Validation to UpdateTicketAsync

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), inside the `UpdateTicketAsync` method, add dependency validation logic after the partial field application and step replacement (from PH6-T06) but before `SaveChangesAsync`. Insert this code block:

```csharp
// Validate that all DependsOnIds reference existing tickets (if provided in update request)
if (request.DependsOnIds != null && request.DependsOnIds.Any())
{
    var existingTicketIds = await _context.Tickets.Select(t => t.Id).ToListAsync(ct);

    foreach (var depId in request.DependsOnIds)
    {
        if (!existingTicketIds.Contains(depId))
        {
            throw new InvalidOperationException(
                $"Dependency ticket ID {depId} does not exist. All dependency IDs must reference existing tickets.");
        }

        // Prevent self-dependency (ticket cannot depend on itself)
        if (depId == ticket.Id)
        {
            throw new InvalidOperationException(
                $"Ticket cannot depend on itself. Dependency ID {depId} is the same as the current ticket ID.");
        }
    }
}
```

This validation runs after the ticket entity fields and steps have been updated but before persistence. The query `_context.Tickets.Select(t => t.Id).ToListAsync(ct)` fetches all existing ticket IDs efficiently without loading full entities. Each provided dependency ID is checked against this set. If any ID does not exist, an `InvalidOperationException` is thrown with a descriptive message identifying the offending ID. Additionally, self-dependency is explicitly rejected (a ticket depending on itself during update — relevant when DependsOnIds includes the ticket's own ID). This exception will be caught by the global ProblemDetails error handler (PH7-T08) and mapped to a 400 Bad Request response per SDS section 14.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Remove Existing Dependencies Before Inserting New Ones

- Step 2. After dependency validation in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), remove all existing `TicketDependency` records for this ticket before inserting the new ones. This ensures a clean replacement of dependencies rather than appending to existing ones. Add this code after the validation block:

```csharp
// Remove existing dependency records for this ticket (clean slate for new dependencies)
if (request.DependsOnIds != null && request.DependsOnIds.Any())
{
    var existingDeps = _context.TicketDependencies
        .Where(d => d.SourceTicketId == ticket.Id);

    _context.TicketDependencies.RemoveRange(existingDeps);
}
```

**Important consideration:** When updating a ticket's dependencies, we must replace the old dependency edges entirely rather than merging with them. The request DTO provides the complete new set of dependencies — any existing dependencies not included in the new list should be removed. Using `RemoveRange` marks these records for deletion by EF Core; they will be deleted on SaveChangesAsync. This approach avoids loading entities into memory unnecessarily and leverages EF Core's change tracking for efficient batch removal.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Wrap Dependency Replacement in Transaction with Circular Detection

- Step 3. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), wrap the dependency replacement and circular detection logic inside an atomic transaction boundary. This ensures that if circular dependency detection fails after removing old dependencies, we can roll back cleanly without leaving the ticket in a state with no dependencies. Add this code block:

```csharp
// Wrap dependency operations in a transaction for atomicity
if (request.DependsOnIds != null && request.DependsOnIds.Any())
{
    using var depTransaction = await _context.Database.BeginTransactionAsync(ct);

    try
    {
        // Remove existing dependencies (already marked for deletion above)
        // and persist the removal before checking circular deps on the proposed graph
        await _context.SaveChangesAsync(ct);

        // Build dependency graph including proposed new edges and detect cycles
        var cyclePath = await DetectCircularDependenciesAsync(ticket.Id, request.DependsOnIds, ct);
        if (cyclePath != null)
        {
            throw new InvalidOperationException(
                $"Circular dependency detected: {string.Join(" -> ", cyclePath)}. Cannot update ticket with these dependencies.");
        }

        // Create new TicketDependency records for each valid dependency
        foreach (var targetId in request.DependsOnIds)
        {
            var dependency = new TicketDependency
            {
                SourceTicketId = ticket.Id,
                TargetTicketId = targetId
            };

            _context.TicketDependencies.Add(dependency);
        }

        await _context.SaveChangesAsync(ct);
        await depTransaction.CommitAsync(ct);
    }
    catch
    {
        await depTransaction.RollbackAsync(ct);
        throw;
    }
}
```

This transaction wrapping ensures atomicity for the dependency replacement operation:
- Old dependencies are removed first (SaveChangesAsync) to establish a clean graph state
- Circular detection runs against the proposed final graph (existing edges minus removed edges plus new edges)
- On cycle detection, the transaction rolls back — restoring the old dependency records
- On success, new dependency records are persisted and committed

**Note:** A nested transaction is used here because PH6-T05 already wraps `CreateTicketAsync` in a transaction. For updates, we do not wrap the entire method (field changes + step replacement) in a single transaction — only the dependency operations. This avoids holding a long-running transaction over field and step modifications that are unlikely to fail. The dependency operations are the ones requiring atomic rollback on cycle detection.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Adapt DetectCircularDependenciesAsync for Update Semantics

- Step 4. The existing `DetectCircularDependenciesAsync` method from PH6-T05 must be adapted to handle update semantics where the graph changes mid-operation. The key difference is that we need to evaluate cycles against the *proposed final state* — i.e., the current dependency graph minus the removed edges for this ticket, plus the new proposed edges. Modify `DetectCircularDependenciesAsync` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to accept an optional parameter indicating which source edges should be excluded (the ones being replaced):

```csharp
/// <summary>
/// Detects circular dependencies by building a directed graph of ticket dependencies
/// and performing DFS traversal to find cycles. For updates, excludes existing edges
/// for the specified source ticket that are being replaced.
/// </summary>
/// <param name="sourceTicketId">The ID of the ticket whose dependencies are changing.</param>
/// <param name="proposedDependencies">The proposed new dependency IDs for the ticket.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>A list representing the cycle path if a cycle is detected, or null if no cycle exists.</returns>
private async Task<List<int>?> DetectCircularDependenciesAsync(
    int sourceTicketId,
    IEnumerable<int> proposedDependencies,
    CancellationToken ct = default)
{
    // Build adjacency list from existing dependencies in the database,
    // excluding edges for the source ticket (these are being replaced)
    var existingDeps = await _context.TicketDependencies
        .Where(d => d.SourceTicketId != sourceTicketId)
        .ToDictionaryAsync(
            d => $"{d.SourceTicketId}-{d.TargetTicketId}",
            d => new { d.SourceTicketId, d.TargetTicketId },
            ct);

    // Build adjacency list: ticket -> list of tickets it depends on
    var graph = new Dictionary<int, List<int>>();

    foreach (var entry in existingDeps.Values)
    {
        if (!graph.ContainsKey(entry.SourceTicketId))
            graph[entry.SourceTicketId] = new List<int>();
        graph[entry.SourceTicketId].Add(entry.TargetTicketId);
    }

    // Add proposed new edges for the source ticket
    if (!graph.ContainsKey(sourceTicketId))
        graph[sourceTicketId] = new List<int>();

    foreach (var depId in proposedDependencies)
    {
        graph[sourceTicketId].Add(depId);
    }

    // Ensure all referenced nodes exist in the graph
    var allNodes = new HashSet<int>(graph.Keys);
    foreach (var edges in graph.Values)
    {
        foreach (var node in edges)
        {
            allNodes.Add(node);
        }
    }
    foreach (var node in allNodes)
    {
        if (!graph.ContainsKey(node))
            graph[node] = new List<int>();
    }

    // DFS cycle detection starting from the source ticket
    var visited = new HashSet<int>();
    var recursionStack = new HashSet<int>();
    var path = new List<int>();

    bool HasCycle(int node)
    {
        visited.Add(node);
        recursionStack.Add(node);
        path.Add(node);

        if (graph.TryGetValue(node, out var neighbors))
        {
            foreach (var neighbor in neighbors)
            {
                if (!visited.Contains(neighbor))
                {
                    if (HasCycle(neighbor))
                        return true;
                }
                else if (recursionStack.Contains(neighbor))
                {
                    // Cycle detected — record the cycle path
                    path.Add(neighbor);
                    var cycleStart = path.IndexOf(neighbor);
                    _cyclePath = path.Skip(cycleStart).ToList();
                    return true;
                }
            }
        }

        recursionStack.Remove(node);
        path.RemoveAt(path.Count - 1);
        return false;
    }

    List<int>? _cyclePath = null;

    if (HasCycle(sourceTicketId))
    {
        return _cyclePath;
    }

    return null;
}
```

Key differences from the create-time detection in PH6-T05:
- The filter `.Where(d => d.SourceTicketId != sourceTicketId)` excludes existing edges for this ticket, since they are being replaced. This means we evaluate cycles against the *proposed final graph state*.
- Self-dependency is already rejected by the validation step (Step 1), so the DFS does not need to handle that edge case explicitly.
- The method remains reusable: it can be called from both `CreateTicketAsync` (PH6-T05) and `UpdateTicketAsync` since the exclusion filter naturally handles both cases — for creates, there are no existing edges to exclude.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Update Return DTO Projection to Reflect New Dependencies

- Step 5. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), update the return value projection at the end of `UpdateTicketAsync` to load and include the updated dependency IDs from the database after all operations complete. The existing code from PH6-T06 already loads dependencies via `_context.TicketDependencies`, but ensure this query runs *after* the transaction commits so it reflects the new state:

```csharp
// Load current (updated) dependencies for the response DTO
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
```

The `DependsOnIds` field now reflects the actual dependencies stored in the database after update — including any changes made by this operation (added or removed edges). When no dependencies exist for this ticket, it returns an empty list consistent with SDS section 8.2 requirements (empty arrays, not null references).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors — the updated `UpdateTicketAsync` method must compile cleanly against the existing interface contract from [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs).
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm: (a) dependency validation queries `_context.Tickets` for existing IDs, (b) invalid dependency IDs throw `InvalidOperationException`, (c) existing TicketDependency records are removed before new ones are inserted, (d) circular detection runs against the proposed final graph state excluding replaced edges, (e) transaction rollback occurs on cycle detection.
- Verification Step 3. If PH6-T13 (DI registration) and PH7-T06 (PUT endpoint) have been completed, start the API and send a PUT request to `/api/tickets/1` with `DependsOnIds: [999]` where ticket ID 999 does not exist — verify the response returns HTTP 400 with ProblemDetails containing an error message about non-existent dependency.
- Verification Step 4. Create two tickets (A and B) where A depends on B, then update B to depend on A — verify that circular dependency detection rejects this update atomically (B's dependencies remain unchanged in the database).
- Verification Step 5. Update a ticket with valid new dependencies replacing old ones — verify the TicketDependencies table reflects only the new edges (old edges removed, new edges inserted) and the response DTO includes correct DependsOnIds values.

## Depends On
PH6-T06 (UpdateTicketAsync partial update flow implementation), PH6-T05 (Circular dependency detection algorithm for create operations)

## References
- [SDS Section 4.2 - TicketDependency Entity](system_design_specification.md#42-ticketdependency-entity) — Junction table entity definition with composite key and CHECK constraint
- [SDS Section 6.1 - PUT /api/tickets/{id}](system_design_specification.md#61-ticket-crud-operations) — Partial update request/response shape including DependsOnIds field
- [SDS Section 8.2 - Schema Design](system_design_specification.md#82-schema-design) — TicketDependencies table structure and foreign key relationships
- [SDS Section 3 - Service Layer Business Rules](system_design_specification.md#3-building-blocks) — Dependencies must reference valid ticket IDs; circular dependency detection within transaction boundary

- Consideration: The update scenario requires evaluating cycles against the *proposed final graph state*, not just the current database state. This means we must exclude existing edges for this ticket before running DFS, then add proposed new edges. Failing to do so would produce false positives: a ticket depending on itself in the current DB (which is being replaced) could incorrectly trigger cycle detection.
- Consideration: A nested transaction is used only around dependency operations, not the entire update method. This avoids holding a long-running transaction over field and step modifications that are unlikely to fail. The dependency operations are the ones requiring atomic rollback on cycle detection.
- Evaluation: Reusing `DetectCircularDependenciesAsync` from PH6-T05 with an exclusion filter (`.Where(d => d.SourceTicketId != sourceTicketId)`) avoids duplicating the DFS algorithm. This single method serves both create and update scenarios, reducing maintenance burden.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Azure Aspire
