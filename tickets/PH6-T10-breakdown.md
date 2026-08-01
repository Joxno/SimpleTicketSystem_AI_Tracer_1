# Implement GetAllAsync returning SummaryTicketDto

## Ticket ID
PH6-T10

## Ticket Title
Implement `GetAllAsync` in `TicketService` to Query Tickets and Project to `SummaryTicketDto` with Truncated Descriptions and Dependency IDs

## Description & Scope

Implement the `GetAllAsync` method in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to retrieve a list of all tickets projected as lightweight `SummaryTicketDto` objects. This method will:

1. Query `_context.Tickets` for ticket data
2. Optionally filter by status when a `status` parameter is provided
3. Optionally search across Name and Description fields using case-insensitive substring matching when a `search` parameter is provided
4. Truncate the Description field to 200 characters maximum per SDS section 6.1
5. Resolve dependency IDs from the `TicketDependencies` junction table for each ticket
6. Return an array of `SummaryTicketDto` objects excluding step details

This method bridges PH6-T09 (ChangeStatusAsync) and PH6-T11 (SearchAsync). The core mechanism is entity-to-DTO projection — transforming full Ticket entities into lightweight summary data optimized for list views, search results, and MCP tool responses.

**In Scope:**
- Implement `GetAllAsync(string? status = null, string? search = null, CancellationToken ct = default)` returning `Task<SummaryTicketDto[]>` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Query `_context.Tickets` with optional status filter and case-insensitive substring search across Name and Description fields
- Truncate Description to 200 characters using `Substring(0, Math.Min(length, 200))` or equivalent logic
- Resolve dependency IDs from `TicketDependencies` junction table for each ticket
- Map results to `SummaryTicketDto` objects (Id, Status, Name, truncated Description, DependsOnIds)
- Return empty array when no tickets match the criteria

**Out of Scope:**
- API endpoint implementation that calls this method (covered by PH7-T03)
- MCP SearchForTicket tool implementation (covered by PH8-T10)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Implement GetAllAsync - Base Query and Status Filtering

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), replace the `GetAllAsync` stub body (currently `throw new NotImplementedException()`) with the method implementation starting with a base query against `_context.Tickets`. Add optional status filtering using case-insensitive comparison:

```csharp
public async Task<SummaryTicketDto[]> GetAllAsync(string? status = null, string? search = null, CancellationToken ct = default)
{
    // Start with base query for all tickets
    var query = _context.Tickets.AsQueryable();

    // Apply optional status filter (case-insensitive)
    if (!string.IsNullOrWhiteSpace(status))
    {
        query = query.Where(t => string.Equals(t.Status, status, StringComparison.OrdinalIgnoreCase));
    }

    // --- Search filtering and projection continues in next steps ---

    return Array.Empty<SummaryTicketDto>();
}
```

This establishes the query foundation using `AsQueryable()` for composable LINQ expressions. The status filter uses case-insensitive comparison (`StringComparison.OrdinalIgnoreCase`) to match config-driven status values regardless of casing differences between API input and stored values. If no status is provided, all tickets are included in the result set.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Add Case-Insensitive Substring Search Filtering

- Step 2. Inside [`TicketService.GetAllAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), after the status filter, add optional search filtering that performs case-insensitive substring matching across both Name and Description fields per SDS section 6.1:

```csharp
    // Apply optional keyword search across Name and Description (case-insensitive)
    if (!string.IsNullOrWhiteSpace(search))
    {
        var searchTerm = search.ToLowerInvariant();
        query = query.Where(t =>
            t.Name != null && t.Name.ToLowerInvariant().Contains(searchTerm) ||
            t.Description != null && t.Description.ToLowerInvariant().Contains(searchTerm));
    }

```

This implements the search scope defined in SDS section 6.1 — both Name and Description fields are searched, and results include tickets where EITHER field contains the search term (OR logic). Using `ToLowerInvariant()` ensures consistent case-insensitive matching regardless of culture settings. The null checks prevent runtime exceptions when Description is null.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Execute Query and Load Related Data

- Step 3. After applying filters, execute the query to materialize ticket entities into memory. Since we need dependency data from the `TicketDependencies` junction table (which is not automatically included in the Ticket entity navigation), load dependencies separately for efficient querying:

```csharp
    // Execute filtered query and get tickets
    var tickets = await query.ToListAsync(ct);

    // Load all ticket dependencies for efficient lookup
    var allDependencies = await _context.TicketDependencies
        .ToListAsync(ct);

```

Loading `TicketDependencies` in a single batch query avoids N+1 query problems. Each dependency record has `SourceTicketId` (the ticket that depends on another) and `TargetTicketId` (the ticket being depended upon). For the summary DTO, we need `DependsOnIds` which represents the target IDs — i.e., tickets that this ticket depends on.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Project Tickets to SummaryTicketDto with Truncation and Dependencies

- Step 4. After loading tickets and dependencies, project each Ticket entity to a `SummaryTicketDto` object. This step handles description truncation (to 200 chars) and dependency ID resolution:

```csharp
    // Project to SummaryTicketDto with truncated descriptions and resolved dependency IDs
    var results = tickets.Select(ticket => new SummaryTicketDto
    {
        Id = ticket.Id,
        Status = ticket.Status,
        Name = ticket.Name,
        Description = ticket.Description != null && ticket.Description.Length > 200
            ? ticket.Description.Substring(0, 200)
            : ticket.Description,
        DependsOnIds = allDependencies
            .Where(d => d.SourceTicketId == ticket.Id)
            .Select(d => d.TargetTicketId)
            .ToList()
    }).ToArray();

    return results;
```

This projection performs three key operations:
1. **Description truncation:** If Description exceeds 200 characters, truncate using `Substring(0, 200)` per SDS section 6.1 list response format. Null descriptions are preserved as null (not converted to empty string).
2. **Dependency ID resolution:** For each ticket, filter the pre-loaded dependencies to find those where `SourceTicketId` matches the current ticket's ID, then extract the `TargetTicketId` values into a list. This represents "tickets that this ticket depends on".
3. **Array conversion:** Convert the LINQ result to an array matching the return type `SummaryTicketDto[]`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Interface Compliance and Build

- Step 5. Verify that the `GetAllAsync` method signature in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) matches the declaration in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The interface should include (as declared in PH6-T01):

```csharp
Task<SummaryTicketDto[]> GetAllAsync(string? status = null, string? search = null, CancellationToken ct = default);
```

If the skeleton implementation from PH6-T02 included a placeholder body like `throw new NotImplementedException()`, replace it with the complete implementation from Steps 1-4 above. Build the project to confirm zero compilation errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

This step ensures interface compliance and that the method is callable from controllers (PH7-T03) and MCP tools (PH8-T10). The `SummaryTicketDto` type must be accessible — verify that the using directive for `SimpleTicketSystem.Api.Dtos` is present at the top of [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) (added in PH6-T02 Step 2).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm `GetAllAsync` contains: (a) base query with optional status filter, (b) optional case-insensitive substring search across Name and Description, (c) batch loading of TicketDependencies for efficient lookup, (d) projection to SummaryTicketDto with description truncation at 200 chars, and (e) dependency ID resolution from the junction table
- Verification Step 3. Start the API via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and create a few test tickets with varying statuses and dependencies, then call `GET /api/tickets` — verify response contains SummaryTicketDto objects without step details
- Verification Step 4. Test status filtering: call `GET /api/tickets?status=Draft` — expect only Draft-status tickets in the response
- Verification Step 5. Test search: create a ticket with Name "Test Alpha" and Description "Some detailed description here", then call `GET /api/tickets?search=alpha` — expect the ticket to appear in results (case-insensitive match)
- Verification Step 6. Verify description truncation: create a ticket with a Description longer than 200 characters, then verify the returned SummaryTicketDto has Description truncated to exactly 200 characters

## Depends On
PH6-T09 (ChangeStatusAsync — establishes query patterns for ticket retrieval and confirms that Ticket entity, AppDbContext, and DTOs are all in place)

## References
- [System Design Specification - Section 4.4: SummaryTicket DTO](system_design_specification.md#44-summaryticket-dto-for-search-results) - Defines the summary DTO shape with truncated description (200 chars), dependency IDs, and exclusion of step details for payload optimization.
- [System Design Specification - Section 6.1: GET /api/tickets Endpoint](system_design_specification.md#endpoint-get-api-tickets) - List endpoint specification showing query parameters (?status=X&search=keyword), response format with SummaryTicket objects, and search scope covering Name and Description fields.
- [System Design Specification - Section 8.2: TicketDependencies Junction Table](system_design_specification.md#schema-design) - Schema for the junction table enabling efficient dependency querying via SQL joins instead of string parsing.
- Consideration: Description truncation is performed in the service layer during projection, NOT at the DTO level. The SummaryTicketDto simply holds a nullable string; the truncation logic (`Substring(0, Math.Min(length, 200))`) lives in `GetAllAsync` to keep the DTO clean and reusable.
- Consideration: Loading all TicketDependencies upfront (batch query) avoids N+1 query problems when projecting many tickets. For small datasets (< 1000 tickets), this approach is efficient. If the dataset grows significantly, consider adding a database index on `TicketDependencies.SourceTicketId` for faster filtering.
- Evaluation: Using LINQ projection in memory (after materializing entities) rather than client-side EF Core queries (`Select().ToListAsync()`) provides more control over truncation logic and dependency resolution. While this loads full Ticket entities into memory, the trade-off is acceptable for a simple system targeting < 100 concurrent users per SDS section 15.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, LINQ, DTOs, Clean Architecture
