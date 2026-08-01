# Implement Circular Dependency Detection

## Ticket ID
PH6-T05

## Ticket Title
Wrap `CreateTicketAsync` in an Atomic Transaction with DFS-Based Circular Dependency Graph Traversal and Rollback on Cycle Detection

## Description & Scope

Extend the existing `CreateTicketAsync` implementation (from PH6-T03, extended by PH6-T04) in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to wrap the entire ticket creation flow inside an atomic database transaction with circular dependency detection. This method will:

1. Begin a database transaction using `IDbContextTransaction` before any writes
2. Build a dependency graph from the existing tickets in the database plus the proposed new dependencies
3. Detect cycles via depth-first search (DFS) traversal of the graph
4. On cycle detection, roll back the entire transaction atomically so no partial state is committed
5. On success, commit the transaction persisting the ticket, steps, and dependency records together

This ticket bridges PH6-T04 (dependency existence validation) and PH6-T06 (update flow). The circular dependency check prevents scenarios like: Ticket A depends on Ticket B, which depends on Ticket C — then creating a new Ticket D that depends on A but is also depended upon by C would form a cycle.

**In Scope:**
- Add transaction wrapping (`BeginTransactionAsync` / `CommitAsync` / `RollbackAsync`) around the create flow in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Implement a DFS-based cycle detection algorithm over the dependency graph
- Query existing dependencies from `TicketDependencies` via `_context.TicketDependencies` to build the current graph
- Integrate the proposed new edges (from `DependsOnIds`) into the graph before checking for cycles
- Throw `InvalidOperationException` with descriptive message identifying the cycle path when detected
- Ensure atomic rollback on any failure within the transaction boundary

**Out of Scope:**
- Circular dependency detection on update operations (covered by PH6-T07)
- Robust DependsOn parsing edge cases like trailing commas and whitespace (covered by PH6-T12)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Add Transaction Wrapping to CreateTicketAsync

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), wrap the body of `CreateTicketAsync` with an EF Core database transaction using `IDbContextTransaction`. Replace the existing flow (validation → entity creation → SaveChangesAsync) with a transaction-scoped version:

```csharp
public async Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto request, CancellationToken ct = default)
{
    // --- Validation (unchanged from PH6-T03) ---
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        throw new InvalidOperationException("Name is required and cannot be empty.");
    }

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

    var status = !string.IsNullOrWhiteSpace(request.Status) ? request.Status : _workflowConfig.DefaultStatus;

    // --- Begin transaction before any writes ---
    using var transaction = await _context.Database.BeginTransactionAsync(ct);

    try
    {
        // Entity construction (unchanged from PH6-T03)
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

        var now = DateTimeOffset.UtcNow;
        ticket.CreatedAt = now;
        ticket.UpdatedAt = now;

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync(ct);

        // --- Dependency validation (from PH6-T04) ---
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
            }

            // --- Circular dependency detection (new in PH6-T05) ---
            var cyclePath = await DetectCircularDependenciesAsync(ticket.Id, request.DependsOnIds, ct);
            if (cyclePath != null)
            {
                throw new InvalidOperationException(
                    $"Circular dependency detected: {string.Join(" -> ", cyclePath)}. Cannot create ticket with these dependencies.");
            }

            // Create TicketDependency records (from PH6-T04)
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
        }

        // --- Commit transaction on success ---
        await transaction.CommitAsync(ct);
    }
    catch
    {
        // Rollback on any failure (InvalidOperationException, DB error, etc.)
        await transaction.RollbackAsync(ct);
        throw;
    }

    // --- Return DTO projection (unchanged from PH6-T03/PH6-T04) ---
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
        DependsOnIds = request.DependsOnIds ?? new List<int>(),
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };
}
```

This transaction wrapping ensures atomicity: if circular dependency detection fails after the ticket is saved, the entire operation (ticket + steps + dependencies) rolls back cleanly. The `using` statement on the transaction ensures disposal even on exceptions. The try-catch block catches all exceptions, performs rollback, and re-throws to propagate the error up the call stack where it will be caught by the global ProblemDetails handler (PH7-T08).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement DFS-Based Circular Dependency Detection Method

- Step 2. Add a new private async method `DetectCircularDependenciesAsync` to [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) that builds a dependency graph and performs DFS cycle detection. Place this method after the public service methods in the class:

```csharp
/// <summary>
/// Detects circular dependencies by building a directed graph of ticket dependencies
/// and performing DFS traversal to find cycles.
/// </summary>
/// <param name="newTicketId">The ID of the newly created ticket.</param>
/// <param name="proposedDependencies">The proposed dependency IDs for the new ticket.</param>
/// <returns>A list representing the cycle path if a cycle is detected, or null if no cycle exists.</returns>
private async Task<List<int>?> DetectCircularDependenciesAsync(
    int newTicketId,
    IEnumerable<int> proposedDependencies,
    CancellationToken ct = default)
{
    // Build adjacency list from existing dependencies in the database
    var existingDeps = await _context.TicketDependencies
        .ToDictionaryAsync(d => d.SourceTicketId, d => d.TargetTicketId, ct);

    // Include proposed new edges (new ticket depends on target tickets)
    foreach (var depId in proposedDependencies)
    {
        if (!existingDeps.ContainsKey(newTicketId))
        {
            existingDeps[newTicketId] = depId;
        }
        else
        {
            // Ticket may have multiple dependencies; store as list for DFS
            // We'll rebuild as a multi-edge adjacency structure below
        }
    }

    // Rebuild as multi-edge adjacency list (ticket -> list of tickets it depends on)
    var graph = new Dictionary<int, List<int>>();

    foreach (var dep in await _context.TicketDependencies.ToListAsync(ct))
    {
        if (!graph.ContainsKey(dep.SourceTicketId))
            graph[dep.SourceTicketId] = new List<int>();
        graph[dep.SourceTicketId].Add(dep.TargetTicketId);
    }

    // Add proposed edges for the new ticket
    if (!graph.ContainsKey(newTicketId))
        graph[newTicketId] = new List<int>();
    foreach (var depId in proposedDependencies)
    {
        graph[newTicketId].Add(depId);
    }

    // DFS cycle detection starting from the new ticket
    var visited = new HashSet<int>();
    var recursionStack = new HashSet<int>();
    var path = new List<int>();

    bool HasCycle(int nodeId)
    {
        visited.Add(nodeId);
        recursionStack.Add(nodeId);
        path.Add(nodeId);

        if (graph.TryGetValue(nodeId, out var neighbors))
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
                    // Cycle detected: extract the cycle path
                    var cycleStart = path.IndexOf(neighbor);
                    _cyclePath = path.GetRange(cycleStart, path.Count - cycleStart)
                        .Append(neighbor).ToList();
                    return true;
                }
            }
        }

        recursionStack.Remove(nodeId);
        path.RemoveAt(path.Count - 1);
        return false;
    }

    List<int>? _cyclePath = null;

    if (HasCycle(newTicketId))
    {
        return _cyclePath;
    }

    return null;
}
```

This method:
- Queries the `TicketDependencies` table to build a directed graph where edges represent "depends on" relationships
- Adds the proposed new edges from the incoming request into the graph
- Performs DFS traversal starting from the new ticket ID, tracking visited nodes and the current recursion stack
- When a node is revisited that is still on the recursion stack, a cycle is detected — the method extracts and returns the cycle path for an informative error message
- Returns `null` when no cycle exists

The graph representation uses adjacency lists (Dictionary + List) to handle tickets with multiple dependencies. The DFS uses iterative backtracking via the `path` list to reconstruct the exact cycle for diagnostic purposes in the error message.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Handle Edge Cases and Self-Dependency Prevention

- Step 3. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add a self-dependency check inside `DetectCircularDependenciesAsync` to prevent the new ticket from depending on itself directly (ticket ID equals one of its own dependency IDs). Add this validation at the start of the method, before building the graph:

```csharp
// Prevent direct self-dependency
if (proposedDependencies.Contains(newTicketId))
{
    _cyclePath = new List<int> { newTicketId, newTicketId };
    return _cyclePath;
}
```

This catches the simplest circular dependency case early: a ticket depending on itself. The CHECK constraint `SourceTicketId != TargetTicketId` in the TicketDependencies table (SDS section 8.2) provides database-level protection, but catching this at the service layer gives a cleaner error message and avoids hitting the database constraint.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Ensure Transaction Rollback Cleans Up Added Entities

- Step 4. Verify that EF Core's change tracker is properly cleaned up on transaction rollback. When `RollbackAsync` is called, the database changes are undone, but EF Core's change tracker still holds references to the added entities. Add explicit state cleanup after rollback in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) by accepting a local variable for the ticket reference so it can be detached if needed:

```csharp
catch (Exception ex)
{
    await transaction.RollbackAsync(ct);

    // Detach tracked entities to prevent stale state in future operations
    _context.ChangeTracker.Clear();

    throw;
}
```

Calling `_context.ChangeTracker.Clear()` after rollback ensures that the failed ticket and its steps are removed from EF Core's change tracker. This prevents issues where a subsequent call to `CreateTicketAsync` might try to re-add entities that EF Core still considers "Added" from the previous failed attempt. The transaction rollback undoes the database changes; clearing the change tracker synchronizes EF Core's in-memory state with the rolled-back database state.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors — the updated `CreateTicketAsync` method with transaction wrapping and cycle detection must compile cleanly against the existing interface contract from [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs).
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm: (a) `BeginTransactionAsync` is called before entity insertion, (b) `DetectCircularDependenciesAsync` method exists with DFS logic, (c) cycle detection runs after dependency validation but before creating TicketDependency records, (d) `CommitAsync` is called on success, (e) `RollbackAsync` and `_context.ChangeTracker.Clear()` are called in the catch block.
- Verification Step 3. If PH6-T13 (DI registration) and PH7-T05 (POST endpoint) have been completed, start the API and test circular dependency detection: create Ticket A (id=1), then Ticket B depending on A (`DependsOnIds: [1]`, id=2), then attempt to create Ticket C that depends on B but also makes B depend on C — this forms a cycle. Verify the response returns HTTP 400 with ProblemDetails containing a message about circular dependency with the detected cycle path.
- Verification Step 4. Test self-dependency: send a POST request where `DependsOnIds` includes the ticket's own ID (this is tricky since the ID is auto-generated; instead, test by creating two tickets then attempting to create a third that creates an indirect cycle through existing dependencies). Verify atomic rollback: after a rejected creation, confirm via database inspection or API query that no partial entities were persisted.
- Verification Step 5. Test successful creation with valid non-circular dependencies: create Ticket A (id=1), then Ticket B depending on A — verify both are created successfully and the transaction commits properly with all data intact (ticket, steps, and dependency records).

## Depends On
PH6-T04 (CreateTicketAsync dependency validation implementation), PH4-T04 (Ticket relationship configuration with junction table)

## References
- [SDS Section 3 - Service Layer Business Rules](system_design_specification.md#3-building-blocks) — Circular dependency detection MUST occur within a transaction boundary; graph traversal validates before commit; atomic rollback on cycle detection
- [SDS Section 4.2 - TicketDependency Entity](system_design_specification.md#42-ticketdependency-entity) — Junction table entity definition with composite key and CHECK constraint preventing self-dependency
- [SDS Section 8.2 - Schema Design](system_design_specification.md#82-schema-design) — TicketDependencies table structure, foreign keys, and `CHECK(SourceTicketId != TargetTicketId)` constraint
- [SDS Section 14 - Error Handling Strategy](system_design_specification.md#14-error-handling-strategy) — Circular dependency detected returns HTTP 400 with ProblemDetails containing clear message about circular reference

- Consideration: The DFS cycle detection runs within the transaction boundary but before creating TicketDependency records. This means we validate the proposed graph state without committing invalid edges. If a cycle is found, rollback undoes the ticket and steps already inserted by SaveChangesAsync.
- Consideration: `_context.ChangeTracker.Clear()` after rollback is critical because EF Core retains entity references in memory even after database rollback. Without clearing, subsequent operations may fail with "entity already being tracked" errors.
- Evaluation: DFS was chosen over BFS for cycle detection because it naturally tracks the recursion path, making it easy to reconstruct and report the exact cycle sequence (e.g., "A -> B -> C -> A") in error messages. For the expected scale (< 100 users, limited tickets), recursive DFS is efficient and readable without risk of stack overflow.
- Evaluation: Using `IDbContextTransaction` via `_context.Database.BeginTransactionAsync()` provides isolation level control and integrates with SQLite's transaction semantics. An alternative would be EF Core's implicit transactions (SaveChangesAsync creates one automatically), but explicit transaction management gives finer control over the commit/rollback boundary around cycle detection.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Azure Aspire
