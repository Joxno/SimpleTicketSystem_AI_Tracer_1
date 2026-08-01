# Implement GET /api/tickets (List)

## Ticket ID
PH7-T03

## Ticket Title
Implement the `GET /api/tickets` Endpoint in TicketsController for Listing, Filtering, and Searching Tickets

## Description & Scope

Implement the HTTP GET endpoint at `/api/tickets` within the `TicketsController` class. This endpoint supports two optional query parameters: `status` (for filtering by ticket status) and `search` (for case-insensitive substring search across Name and Description fields). The endpoint delegates to `ITicketService.GetAllAsync()` or `ITicketService.SearchAsync()` depending on whether a search term is provided, and returns an HTTP 200 response with an array of `SummaryTicketDto` objects.

This ticket implements only the list/query endpoint — detail retrieval, creation, update, and deletion are covered by subsequent tickets (PH7-T04 through PH7-T07).

**In Scope:**
- Add `[HttpGet]` action method to `TicketsController` for listing tickets
- Accept optional query parameters `status` and `search` via URL binding
- Delegate to `ITicketService.GetAllAsync()` when no search term is provided (with optional status filtering)
- Delegate to `ITicketService.SearchAsync()` when a search term is provided
- Return HTTP 200 with the list of `SummaryTicketDto` objects
- Add XML documentation comments for Swagger integration
- Verify the endpoint compiles and responds correctly

**Out of Scope:**
- Implementing service layer methods (GetAllAsync, SearchAsync) — covered by PH6-T10 and PH6-T11
- Adding model validation attributes on query parameters (query params are optional and not validated server-side)
- Error handling middleware or ProblemDetails configuration (covered by PH7-T08)

## Implementation Steps

### Phase 1: Add Using Directive for HTTP Verb Attributes

- Step 1. Verify that `SimpleTicketSystem.Api/Controllers/TicketsController.cs` already includes the `using Microsoft.AspNetCore.Mvc;` directive from PH7-T02. This import provides `[HttpGet]`, `[FromQuery]`, `OkObjectResult`, and other MVC attributes needed for the list endpoint.

If the file was created by PH7-T02, this using directive should already be present. Confirm its presence before proceeding to avoid duplicate imports.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define GET /api/tickets Action Method Signature

- Step 2. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the `[HttpGet]` action method with optional query parameters for status filtering and keyword search:

```csharp
/// <summary>
/// GET /api/tickets — List all tickets, optionally filtered by status or searched by keyword.
/// </summary>
/// <param name="status">Optional status filter (e.g., Draft, Ready, InProgress, Completed).</param>
/// <param name="search">Optional case-insensitive substring search across Name and Description fields.</param>
/// <returns>Array of SummaryTicketDto objects representing the filtered/searched ticket list.</returns>
[HttpGet]
public async Task<ActionResult<List<SummaryTicketDto>>> GetTickets(
    [FromQuery] string? status = null,
    [FromQuery] string? search = null)
{
}
```

The `[HttpGet]` attribute maps HTTP GET requests to this method. Since the controller has `[Route("api/tickets")]`, this method responds to `GET /api/tickets`. The `[FromQuery]` attribute explicitly binds the parameters from URL query strings (e.g., `?status=Draft&search=keyword`). ASP.NET Core can infer `[FromQuery]` for simple types, but being explicit improves code clarity and Swagger documentation quality. Both parameters are nullable (`string?`) since they are optional — a request to `/api/tickets` with no query params should return all tickets. The return type `ActionResult<List<SummaryTicketDto>>` allows returning either the data (via `Ok()`) or an error response in the future if needed.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Implement Search Branch (When Search Term Is Provided)

- Step 3. Inside the method body of `GetTickets` in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the conditional logic that delegates to `ITicketService.SearchAsync()` when a non-empty search term is provided:

```csharp
[HttpGet]
public async Task<ActionResult<List<SummaryTicketDto>>> GetTickets(
    [FromQuery] string? status = null,
    [FromQuery] string? search = null)
{
    List<SummaryTicketDto> tickets;

    if (!string.IsNullOrWhiteSpace(search))
    {
        tickets = await _ticketService.SearchAsync(search);
    }
    else
    {
        tickets = await _ticketService.GetAllAsync();
    }
}
```

When a search term is provided, the endpoint calls `SearchAsync(search)` which performs case-insensitive substring matching across Name and Description fields (implemented in PH6-T11). When no search term is present, it falls through to `GetAllAsync()` which returns all tickets (implemented in PH6-T10). The `string.IsNullOrWhiteSpace` check ensures that empty strings or whitespace-only values are treated as "no search", avoiding unnecessary database queries.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Apply Status Filter When Provided (Post-Query Filtering)

- Step 4. After retrieving the ticket list from the service layer in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, apply an in-memory status filter if a non-empty status parameter was provided:

```csharp
    List<SummaryTicketDto> tickets;

    if (!string.IsNullOrWhiteSpace(search))
    {
        tickets = await _ticketService.SearchAsync(search);
    }
    else
    {
        tickets = await _ticketService.GetAllAsync();
    }

    if (!string.IsNullOrWhiteSpace(status))
    {
        tickets = tickets.Where(t => t.Status == status).ToList();
    }
```

The status filter is applied after the service call as a post-filter. This approach keeps the service layer simple (SearchAsync and GetAllAsync don't need to know about status filtering logic) while still supporting combined queries like `?status=Draft&search=keyword`. The LINQ `Where` clause performs an exact string match on the Status property of each SummaryTicketDto. For the expected data volume (< 100 concurrent users per SDS), in-memory filtering is performant and avoids adding complexity to the service layer or database queries.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Return HTTP 200 with Ticket List

- Step 5. Complete the `GetTickets` method body by returning the filtered ticket list wrapped in an `Ok()` result helper:

```csharp
    if (!string.IsNullOrWhiteSpace(status))
    {
        tickets = tickets.Where(t => t.Status == status).ToList();
    }

    return Ok(tickets);
}
```

The `Ok(tickets)` call creates an `OkObjectResult` with HTTP status code 200. ASP.NET Core's JSON serialization (System.Text.Json) will automatically serialize the `List<SummaryTicketDto>` to a JSON array. The `[ApiController]` attribute on the controller ensures that collection return types are serialized as arrays rather than wrapped objects, matching the SDS section 6.1 response format.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Verify Build Succeeds

- Step 6. Build the Api project to confirm the endpoint compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `GetTickets` method references `_ticketService.GetAllAsync()` and `_ticketService.SearchAsync()`, which are defined in the `ITicketService` interface (created in PH6-T01). Since PH7-T03 depends on PH7-T02, and PH7-T02 depends on PH7-T01, and those depend on PH6-T13 (which registers ITicketService), the service interface should be available at compile time.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm the `GetTickets` method exists with `[HttpGet]`, accepts optional `status` and `search` query parameters, delegates to `_ticketService.SearchAsync()` or `_ticketService.GetAllAsync()`, applies status filtering when provided, and returns `Ok(tickets)`.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and send a GET request to `/api/tickets` — verify it returns HTTP 200 with an empty JSON array (since no tickets exist yet): `[]`.
- Verification Step 4. After creating at least one ticket (via database seed or another endpoint), call `GET /api/tickets?status=Draft` and confirm only Draft-status tickets are returned in the response array.
- Verification Step 5. Call `GET /api/tickets?search=test` with a keyword matching a ticket's Name or Description — verify the search returns matching tickets as SummaryTicketDto objects (without step details).
- Verification Step 6. Check Swagger UI at `/swagger` — the GET /api/tickets endpoint should appear under TicketsController with parameter descriptions for `status` and `search`, and the response schema should show an array of SummaryTicketDto.

## Depends On
PH7-T02 (TicketsController base structure created), PH6-T13 (ITicketService registered in DI container — GetAllAsync and SearchAsync must be available)

## References
- [ASP.NET Core query parameter binding](https://learn.microsoft.com/aspnet/core/web-api/basic-http-controller#binding-query-string-and-route-data) - Official guide on `[FromQuery]` attribute and automatic query string model binding
- [HttpGet attribute for routing](https://learn.microsoft.com/aspnet/core/mvc/controllers/routing#http-method-routing) - Documentation on HTTP method routing attributes in ASP.NET Core MVC controllers
- [OkObjectResult serialization](https://learn.microsoft.com/aspnet/core/web-api/serialization) - JSON serialization behavior for collection return types with `[ApiController]`
- Consideration: Status filtering is applied in-memory (LINQ Where) rather than at the database level. For the expected scale (< 100 concurrent users), this is acceptable and keeps the service layer simpler. If performance becomes a concern, the status filter could be pushed down into GetAllAsync as an optional parameter with EF Core `Where` translation.
- Consideration: The search and status parameters can be combined (`?status=Draft&search=keyword`). The current implementation applies both filters sequentially — first search (at DB level via SearchAsync), then status filter (in-memory). This means a ticket matching the search term but with a different status will be excluded, which is the expected AND behavior.
- Evaluation: Post-filtering for status was chosen over adding a status parameter to GetAllAsync/SearchAsync because it avoids bloating service method signatures with optional filter parameters. The controller layer is the appropriate place for combining orthogonal filters (search + status) without modifying the core business logic interface.

## Technology
C#, .NET 10, ASP.NET Core MVC, ApiController, Entity Framework Core, SQLite, Azure Aspire
