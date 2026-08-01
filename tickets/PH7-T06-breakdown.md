# Implement PUT /api/tickets/{id} (Partial Update)

## Ticket ID
PH7-T06

## Ticket Title
Implement the `PUT /api/tickets/{id}` Endpoint in TicketsController for Partial Updates to Existing Tickets

## Description & Scope

Implement the HTTP PUT endpoint at `/api/tickets/{id}` within the `TicketsController` class. This endpoint accepts a JSON body conforming to `UpdateTicketRequestDto` (where all fields are nullable/optional), validates that the target ticket exists, delegates to `ITicketService.UpdateAsync(id, dto)` to apply only the provided fields while preserving unchanged values, and returns an HTTP 200 OK response with the full updated `TicketDetailDto` object including refreshed audit timestamps. On failure (e.g., ticket not found, invalid dependency IDs, circular dependency), the endpoint returns the appropriate ProblemDetails error response (404 for missing tickets, 400 for validation/business rule violations).

This endpoint implements partial update semantics — fields omitted from the request body retain their existing values and are NOT nullified. This deviation from strict RESTful PUT semantics is explicitly documented in Swagger/OpenAPI documentation to prevent confusion for API consumers expecting full-resource replacement behavior.

**In Scope:**
- Add `[HttpPut("{id}")]` action method to `TicketsController` for partial update of an existing ticket
- Accept `UpdateTicketRequestDto` via `[FromBody]` binding with path parameter `{id}`
- Validate that the target ticket exists (return 404 ProblemDetails if not found)
- Delegate to `ITicketService.UpdateAsync(id, dto)` to apply partial updates
- Return HTTP 200 OK with the full updated `TicketDetailDto` object on success
- Handle service-layer exceptions (e.g., invalid dependency IDs, circular dependencies) as 400 ProblemDetails
- Add XML documentation comments for Swagger integration explicitly noting "Partial Update" semantics
- Document in Swagger that this is a partial update endpoint (not strict full-resource replacement)
- Verify the endpoint compiles and responds correctly

**Out of Scope:**
- Implementing service layer method `UpdateAsync` — covered by PH6-T06 through PH6-T07 (partial update flow, dependency validation + circular check)
- Global error handler middleware (covered by PH7-T08)
- Model state validation for required fields — UpdateTicketRequestDto has no required field constraints since all fields are optional

## Implementation Steps

### Phase 1: Verify Prerequisites and Using Directives

- Step 1. Confirm that the controller file exists at `SimpleTicketSystem.Api/Controllers/TicketsController.cs` with the existing endpoints from PH7-T02 through PH7-T05 already implemented. Verify that required using directives are present:
  - `using Microsoft.AspNetCore.Mvc;` — provides `[HttpPut]`, `[FromBody]`, `ProblemDetails` helpers
  - `using SimpleTicketSystem.Api.Dtos;` — provides `UpdateTicketRequestDto` and `TicketDetailDto` types

If PH7-T02 through PH7-T05 completed successfully, these should already be in place. Confirm their presence before proceeding to avoid duplicate imports or missing types.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define PUT /api/tickets/{id} Action Method Signature

- Step 2. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the `[HttpPut("{id}")]` action method that accepts a ticket ID from the route and an `UpdateTicketRequestDto` from the request body:

```csharp
/// <summary>
/// PUT /api/tickets/{id} — Partial update of an existing ticket. Only provided fields are modified; omitted fields retain their existing values.
/// </summary>
/// <param name="id">The ID of the ticket to update.</param>
/// <param name="dto">Partial update data with only the fields to be changed.</param>
/// <returns>The updated TicketDetailDto with refreshed audit timestamps.</returns>
/// <response code="200">Returns the updated ticket with full details.</response>
/// <response code="400">Invalid input data or business rule violation (e.g., invalid dependencies, circular dependency).</response>
/// <response code="404">Ticket not found.</response>
[HttpPut("{id}")]
public async Task<ActionResult<TicketDetailDto>> UpdateTicket(int id, [FromBody] UpdateTicketRequestDto dto)
{
}
```

The `[HttpPut("{id}")]` attribute maps HTTP PUT requests with a path parameter to this method. Combined with the controller-level `[Route("api/tickets")]`, this responds to `PUT /api/tickets/{id}`. The `{id}` route parameter is bound from the URL path and passed as an integer. The `[FromBody]` attribute tells ASP.NET Core to deserialize the JSON request body into an `UpdateTicketRequestDto` object using System.Text.Json.

The XML documentation comments (`/// <summary>`, `/// <response>`) are picked up by Swagger/OpenAPI to generate rich endpoint documentation. Critically, the summary text explicitly states "Partial update" and explains that omitted fields retain existing values — this is required per SDS section 11.4 to prevent confusion for API consumers expecting strict PUT semantics (full resource replacement).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Check Ticket Existence Before Update

- Step 3. Inside the method body of `UpdateTicket` in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, first verify that the target ticket exists by calling the service layer's `GetByIdAsync`:

```csharp
[HttpPut("{id}")]
public async Task<ActionResult<TicketDetailDto>> UpdateTicket(int id, [FromBody] UpdateTicketRequestDto dto)
{
    var existing = await _ticketService.GetByIdAsync(id);
    if (existing == null)
    {
        return NotFound(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = "Not Found",
                Detail = $"Ticket with ID {id} not found."
            });
    }
}
```

Before attempting the update, we verify the ticket exists. The `GetByIdAsync` method (implemented in PH6-T02) returns a `TicketDetailDto` or `null`. When the ticket does not exist, we return HTTP 404 with a ProblemDetails response following RFC 7807 format as specified in SDS section 14:
- `type`: URI identifying the error class (RFC 9110 section for 404)
- `title`: Short human-readable summary ("Not Found")
- `detail`: Detailed explanation including the ticket ID that was not found

This early existence check ensures we return a proper 404 before delegating to the update service method, which may throw exceptions for business rule violations. It also provides a clear, structured error response rather than letting a null reference propagate as an unhandled 500 error.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Call Service Layer to Apply Partial Update

- Step 4. After confirming the ticket exists in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, call `_ticketService.UpdateAsync(id, dto)` to apply the partial update and handle business rule exceptions:

```csharp
    var existing = await _ticketService.GetByIdAsync(id);
    if (existing == null)
    {
        return NotFound(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = "Not Found",
                Detail = $"Ticket with ID {id} not found."
            });
    }

    try
    {
        var ticket = await _ticketService.UpdateAsync(id, dto);
    }
```

The `UpdateAsync` method (implemented in the service layer per PH6-T06 through PH6-T07) performs:
- Partial update applying only provided fields from the DTO; unchanged fields retain existing values
- Step replacement by removing old steps and inserting new ones for the affected step type
- Dependency validation (verifying DependsOnIds reference existing tickets)
- Circular dependency detection via graph traversal within a transaction boundary
- Automatic refresh of the `UpdatedAt` audit timestamp

If any business rule is violated, the service layer throws an exception (e.g., `InvalidOperationException` for circular dependencies). The try-catch block captures these exceptions so they can be mapped to structured ProblemDetails responses rather than raw 500 errors.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Handle Service Layer Business Rule Errors and Return Success Response

- Step 5. Complete the `UpdateTicket` method in `SimpleTicketSystem.Api/Controllers/TicketsController.cs` by adding a catch block for business rule violations and returning the updated ticket on success:

```csharp
    try
    {
        var ticket = await _ticketService.UpdateAsync(id, dto);

        return Ok(ticket);
    }
    catch (Exception ex)
    {
        return BadRequest(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Title = "Bad Request",
                Detail = ex.Message
            });
    }
}
```

On success, the `Ok()` helper creates an `ObjectResult` with HTTP status code 200 OK and serializes the updated `TicketDetailDto` as JSON in the response body. The returned ticket includes:
- All original fields that were not modified (preserved by partial update semantics)
- Updated fields from the request DTO
- Refreshed `UpdatedAt` timestamp reflecting this modification
- Original `CreatedAt` timestamp (unchanged)

When the service layer throws an exception (e.g., for circular dependency detection, invalid dependency IDs, or step content validation), the catch block converts it to a 400 ProblemDetails response. The `Detail` field uses `ex.Message` which should contain a descriptive error message from the service layer explaining what went wrong (e.g., "Circular dependency detected: Ticket A → Ticket B → Ticket A").

This ensures that business rule violations are returned as structured, machine-readable 400 errors rather than unstructured 500 server errors. The `[ApiController]` attribute automatically serializes ProblemDetails to JSON in the response body.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Verify Build Succeeds

- Step 6. Build the Api project to confirm the endpoint compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `UpdateTicket` method references `_ticketService.UpdateAsync(id, dto)` which is defined in the `ITicketService` interface (created in PH6-T01). Since PH7-T06 depends on PH7-T05, and those depend on PH6-T13 (which registers ITicketService), the service interface should be available at compile time. The `UpdateTicketRequestDto` type must also be present from Phase 3 (PH3-T08) and `TicketDetailDto` from PH3-T06.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm the `UpdateTicket` method exists with `[HttpPut("{id}")]`, accepts `int id` from route and `UpdateTicketRequestDto` via `[FromBody]`, checks ticket existence returning 404 ProblemDetails, delegates to `_ticketService.UpdateAsync(id, dto)`, returns `Ok(ticket)` on success, and returns `BadRequest()` with ProblemDetails on service-layer exceptions.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and send a PUT request to `/api/tickets/99999` (non-existent ID) — verify it returns HTTP 404 with ProblemDetails JSON containing "Not Found" title and descriptive detail message.
- Verification Step 4. Create a test ticket first via POST, then send a partial PUT request to `/api/tickets/{id}` with only the Name field changed (e.g., `{"name": "Updated Name"}`) — verify it returns HTTP 200 OK with the full TicketDetailDto where Name is updated but Description, Steps, and Dependencies remain unchanged. Confirm UpdatedAt timestamp was refreshed while CreatedAt remained the same.
- Verification Step 5. Send a PUT request with invalid dependency IDs (e.g., `{"name": "Test", "dependsOnIds": [99999]}`) — verify it returns HTTP 400 with ProblemDetails containing a descriptive error about non-existent ticket references.
- Verification Step 6. Check Swagger UI at `/swagger` — the PUT /api/tickets/{id} endpoint should appear under TicketsController with request body schema (UpdateTicketRequestDto), response schemas for both 200 (TicketDetailDto) and error responses (400/404 ProblemDetails). The summary description must explicitly mention "Partial Update" semantics.

## Depends On
PH7-T05 (POST /api/tickets endpoint implemented — establishes controller pattern and service delegation flow), PH6-T13 (ITicketService registered in DI container — UpdateAsync must be available)

## References
- [ASP.NET Core PUT endpoints](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/put-endpoints) - Official guide on creating PUT endpoints with path parameters and request body binding
- [Partial updates in ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/basic-http-operations#partial-updates) - Documentation on implementing partial update semantics where omitted fields are preserved
- [ProblemDetails in ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/problem-details) - Documentation on RFC 7807 ProblemDetails support and error response formatting
- [HTTP status codes for REST APIs](https://tools.ietf.org/html/rfc9110#section-15.5) - RFC 9110 defining standard HTTP status semantics including 200 OK, 400 Bad Request, and 404 Not Found
- Consideration: The PUT endpoint uses partial update semantics rather than strict full-resource replacement. This is documented in both the XML doc comments (for Swagger) and the SDS section 11.4. An alternative would be to add a separate PATCH endpoint for partial updates while keeping PUT as full replacement, but this adds unnecessary complexity for a simple system where partial updates are the primary use case.
- Evaluation: Ticket existence is checked explicitly before calling UpdateAsync rather than relying on the service layer to return null or throw. This provides a clean separation of concerns — the controller handles HTTP-level errors (404) while the service layer handles business rule violations (circular dependencies, invalid references).

## Technology
C#, .NET 10, ASP.NET Core MVC, ApiController, Entity Framework Core, SQLite, Azure Aspire, ProblemDetails (RFC 7807), Swagger/OpenAPI
