# Implement SearchAsync with Case-Insensitive Substring Match

## Ticket ID
PH6-T11

## Ticket Title
Implement `SearchAsync` in `TicketService` to Perform Case-Insensitive Substring Search Across Name and Description Fields Returning `SummaryTicketDto` Objects

## Description & Scope

Implement the `SearchAsync` method in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to search for tickets by keyword across both Name and Description fields using case-insensitive substring matching. This method will:

1. Accept a required non-null search query parameter
2. Query `_context.Tickets` filtering for tickets where EITHER Name or Description contains the search term (case-insensitive)
3. Load related dependency data from `TicketDependencies` junction table
4. Project results to `SummaryTicketDto` objects with truncated descriptions and resolved dependency IDs
5. Return an array of matching `SummaryTicketDto` objects

This ticket bridges PH6-T10 (GetAllAsync summary listing) and PH6-T12 (Robust DependsOn parsing). The core mechanism is case-insensitive substring search — matching SDS section 6.1 requirements where the `search` parameter searches both Name and Description fields, returning tickets where EITHER field contains the term. Unlike `GetAllAsync`, this method requires a non-null search query and always applies filtering.

**In Scope:**
- Implement `SearchAsync(string query, CancellationToken ct = default)` returning `Task<SummaryTicketDto[]>` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Validate that the input `query` parameter is not null or whitespace; throw `ArgumentException` if invalid
- Query `_context.Tickets` with case-insensitive substring matching across Name and Description fields using OR logic
- Load all ticket dependencies from `TicketDependencies` for efficient lookup (avoiding N+1 queries)
- Truncate Description to 200 characters maximum per SDS section 6.1
- Resolve dependency IDs from the `TicketDependencies` junction table for each matching ticket
- Map results to `SummaryTicketDto` objects (Id, Status, Name, truncated Description, DependsOnIds)
- Return empty array when no tickets match the search criteria

**Out of Scope:**
- API endpoint implementation that calls this method (covered by PH7-T03 which uses GetAllAsync with search parameter)
- MCP SearchForTicket tool implementation (covered by PH8-T10)
- Status filtering combined with search (that is handled by `GetAllAsync` with both parameters)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Implement SearchAsync - Method Signature and Input Validation

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add the `SearchAsync` method implementing the signature declared in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). Start with input validation to ensure the search query is not null or empty:

```csharp
public async Task<SummaryTicketDto[]> SearchAsync(string query, CancellationToken ct = default)
{
    if (string.IsNullOrWhiteSpace(query))
    {
        throw new ArgumentException("Search query cannot be null or whitespace.", nameof(query));
    }

    // --- Search filtering continues in next step ---

    return Array.Empty<SummaryTicketDto>();
}
```

This method requires a non-null, non-empty search query — unlike `GetAllAsync` where the search parameter is optional. The validation at the top of the method fails fast with a clear error message if an invalid query is provided. This prevents unnecessary database queries for meaningless searches and provides immediate feedback to callers (API controllers or MCP tools).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Build Case-Insensitive Substring Search Query

- Step 2. Inside [`TicketService.SearchAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), after input validation, build a LINQ query that filters tickets by case-insensitive substring matching across both Name and Description fields per SDS section 6.1:

```csharp
    // Normalize search term for case-insensitive comparison
    var searchTerm = query.ToLowerInvariant();

    // Query tickets where Name OR Description contains the search term (case-insensitive)
    var queryable = _context.Tickets.Where(t =>
        t.Name != null && t.Name.ToLowerInvariant().Contains(searchTerm) ||
        t.Description != null && t.Description.ToLowerInvariant().Contains(searchTerm));

```

This implements the search scope defined in SDS section 6.1 — both Name and Description fields are searched, and results include tickets where EITHER field contains the search term (OR logic). Using `ToLowerInvariant()` ensures consistent case-insensitive matching regardless of culture settings. The null checks on Name and Description prevent runtime exceptions when these optional fields are null. The normalized `searchTerm` is computed once outside the LINQ expression for clarity, though EF Core will translate the `.Contains()` calls to SQL `LIKE` or equivalent patterns automatically.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Execute Query and Load Related Dependency Data

- Step 3. After building the filtered query, execute it to materialize ticket entities into memory. Since we need dependency data from the `TicketDependencies` junction table (not automatically included in Ticket navigation properties), load dependencies separately for efficient batch querying:

```csharp
    // Execute filtered query and get matching tickets
    var tickets = await queryable.ToListAsync(ct);

    // Load all ticket dependencies for efficient lookup (avoids N+1 queries)
    var allDependencies = await _context.TicketDependencies
        .ToListAsync(ct);

```

Loading `TicketDependencies` in a single batch query avoids N+1 query problems. Each dependency record has `SourceTicketId` (the ticket that depends on another) and `TargetTicketId` (the ticket being depended upon). For the summary DTO, we need `DependsOnIds` which represents the target IDs — i.e., tickets that this ticket depends on. This approach is consistent with the pattern established in PH6-T10's `GetAllAsync` implementation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Project Results to SummaryTicketDto with Truncation and Dependencies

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

This projection logic mirrors the approach used in PH6-T10's `GetAllAsync`, ensuring consistency across service methods that produce summary data for list views and MCP tool responses.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Interface Compliance and Build

- Step 5. Verify that the `SearchAsync` method signature in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) matches the declaration in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The interface should include (as declared in PH6-T01):

```csharp
Task<SummaryTicketDto[]> SearchAsync(string query, CancellationToken ct = default);
```

If the skeleton implementation from PH6-T02 included a placeholder body like `throw new NotImplementedException()`, replace it with the complete implementation from Steps 1-4 above. Build the project to confirm zero compilation errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

This step ensures interface compliance and that the method is callable from controllers (PH7-T03) and MCP tools (PH8-T10). The `SummaryTicketDto` type must be accessible — verify that the using directive for `SimpleTicketSystem.Api.Dtos` is present at the top of [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) (added in PH6-T02 Step 2).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm `SearchAsync` contains: (a) input validation rejecting null/whitespace queries, (b) case-insensitive substring search across Name and Description using OR logic, (c) batch loading of TicketDependencies for efficient lookup, (d) projection to SummaryTicketDto with description truncation at 200 chars, and (e) dependency ID resolution from the junction table
- Verification Step 3. Start the API via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and create test tickets with known names/descriptions, then call `GET /api/tickets?search=keyword` — verify response contains matching SummaryTicketDto objects without step details
- Verification Step 4. Test case-insensitive search: create a ticket with Name "Test Alpha", then search for `"alpha"`, `"ALPHA"`, and `"AlPhA"` — all should return the same result regardless of casing
- Verification Step 5. Test OR logic: create two tickets — one matching by Name only, another matching by Description only — verify both appear in search results when searching for a term present in either field
- Verification Step 6. Verify that calling `SearchAsync` with an empty or whitespace query throws `ArgumentException` (testable via direct service call or API error handler)

## Depends On
PH6-T10 (GetAllAsync — establishes the summary DTO projection pattern, dependency loading approach, and confirms that Ticket entity, AppDbContext, SummaryTicketDto, and TicketDependencies are all in place)

## References
- [System Design Specification - Section 4.4: SummaryTicket DTO](system_design_specification.md#44-summaryticket-dto-for-search-results) - Defines the summary DTO shape with truncated description (200 chars), dependency IDs, and exclusion of step details for payload optimization.
- [System Design Specification - Section 6.1: GET /api/tickets Endpoint](system_design_specification.md#endpoint-get-api-tickets) - Search scope specification showing that both Name and Description fields are searched using case-insensitive substring matching with OR logic.
- [System Design Specification - Section 8.2: TicketDependencies Junction Table](system_design_specification.md#schema-design) - Schema for the junction table enabling efficient dependency querying via SQL joins instead of string parsing.
- Consideration: The search query parameter is required (non-nullable) in `SearchAsync`, unlike the optional search parameter in `GetAllAsync`. This enforces that callers must provide a meaningful search term, preventing accidental full-table scans through the search method. Use `GetAllAsync` with no parameters for listing all tickets.
- Consideration: EF Core translates `.Contains()` on string properties to SQL `LIKE` patterns. For SQLite, this becomes `LIKE '%term%'`. The case-insensitive behavior depends on SQLite collation — ensure the database uses a case-insensitive collation (default for TEXT columns in SQLite is case-insensitive for ASCII). Using `ToLowerInvariant()` provides an additional safety layer.
- Evaluation: Implementing search as a separate method (`SearchAsync`) rather than delegating to `GetAllAsync(search: query)` keeps the API surface clean with distinct semantics — one method for listing/filtering (optional params) and another for dedicated searching (required param). This also allows future enhancements like full-text search or ranking without affecting GetAllAsync.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, LINQ, DTOs, Clean Architecture
