# Implement GET /api/tickets/{id} (Detail)

## Ticket ID
PH7-T04

## Ticket Title
Implement the `GET /api/tickets/{id}` Endpoint in TicketsController for Retrieving Full Ticket Detail

## Description & Scope

Implement the HTTP GET endpoint at `/api/tickets/{id}` within the `TicketsController` class. This endpoint accepts a path parameter `id` (integer ticket ID), delegates to `ITicketService.GetByIdAsync(id)` to retrieve the full ticket data, and returns an HTTP 200 response with a complete `TicketDetailDto` object including all steps (ImplementationSteps, ValidationSteps), dependencies, and audit timestamps. If no ticket exists for the given ID, the endpoint returns HTTP 404 with a ProblemDetails error response.

This ticket implements only the detail retrieval endpoint — list/query is covered by PH7-T03, creation/update/deletion are covered by subsequent tickets (PH7-T05 through PH7-T07).

**In Scope:**
- Add `[HttpGet("{id}")]` action method to `TicketsController` for retrieving a single ticket by ID
- Accept integer path parameter `id` via route binding
- Delegate to `ITicketService.GetByIdAsync(id)` to fetch full ticket data
- Return HTTP 200 with the complete `TicketDetailDto` object on success
- Return HTTP 404 with ProblemDetails when ticket is not found
- Add XML documentation comments for Swagger integration
- Verify the endpoint compiles and responds correctly

**Out of Scope:**
- Implementing service layer method `GetByIdAsync` — covered by PH6-T01/PH6-T02 (interface definition and skeleton)
- Adding model validation on the path parameter (integer binding is automatic)
- Error handling middleware or global ProblemDetails configuration (covered by PH7-T08)

## Implementation Steps

### Phase 1: Verify Prerequisites and Using Directives

- Step 1. Confirm that `SimpleTicketSystem.Api/Controllers/TicketsController.cs` exists from PH7-T02 with the `[ApiController]`, `[Route("api/tickets")]` attributes, and injected `_ticketService` field of type `ITicketService`. Verify that required using directives are present:
  - `using Microsoft.AspNetCore.Mvc;` — provides `[HttpGet]`, `[FromRoute]`, `OkObjectResult`, `ProblemDetails` helpers
  - `using SimpleTicketSystem.Api.Models.Dtos;` — provides `TicketDetailDto` type

If PH7-T02 completed successfully, these should already be in place. Confirm their presence before proceeding to avoid duplicate imports or missing types.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define GET /api/tickets/{id} Action Method Signature

- Step 2. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the `[HttpGet("{id}")]` action method that accepts an integer path parameter for the ticket ID:

```csharp
/// <summary>
/// GET /api/tickets/{id} — Retrieve full details of a specific ticket by ID.
/// </summary>
/// <param name="id">Unique identifier of the ticket to retrieve.</param>
/// <returns>Full TicketDetailDto with all steps, dependencies, and audit timestamps.</returns>
/// <response code="200">Returns the full ticket detail.</response>
/// <response code="404">Ticket not found.</response>
[HttpGet("{id}")]
public async Task<ActionResult<TicketDetailDto>> GetTicketById(int id)
{
}
```

The `[HttpGet("{id}")]` attribute maps HTTP GET requests with a path parameter to this method. Combined with the controller-level `[Route("api/tickets")]`, this responds to `GET /api/tickets/{id}` where `{id}` is an integer. The parameter type `int` ensures ASP.NET Core's model binding automatically validates that the path segment is a valid integer — non-numeric values will result in HTTP 400 before reaching the method body. The return type `ActionResult<TicketDetailDto>` allows returning either the data (via `Ok()`) or an error response (via `NotFound()`).

The XML documentation comments (`/// <summary>`, `/// <response>`) are picked up by Swagger/OpenAPI to generate rich endpoint documentation with expected HTTP status codes and descriptions.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Call Service Layer to Retrieve Ticket Detail

- Step 3. Inside the method body of `GetTicketById` in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, call `_ticketService.GetByIdAsync(id)` to fetch the full ticket data:

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<TicketDetailDto>> GetTicketById(int id)
{
    var ticket = await _ticketService.GetByIdAsync(id);
}
```

The `GetByIdAsync` method (implemented in the service layer per PH6-T01/PH6-T02 interface contract) returns a `TicketDetailDto?` — it returns `null` when no ticket exists for the given ID, or a fully populated `TicketDetailDto` with all properties including ImplementationSteps, ValidationSteps, DependsOnIds, CreatedAt, and UpdatedAt. This matches the SDS section 6.1 response format for the detail endpoint.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Handle Not-Found Case with ProblemDetails Response

- Step 4. After calling the service layer in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, check if the returned ticket is null and return a 404 ProblemDetails response:

```csharp
    var ticket = await _ticketService.GetByIdAsync(id);

    if (ticket == null)
    {
        return NotFound(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = "Not Found",
                Detail = $"Ticket with ID {id} not found"
            });
    }
```

When the service returns `null`, this means no ticket exists for the given ID. The `NotFound()` helper creates an `ObjectResult` with HTTP status code 404. The ProblemDetails object follows RFC 7807 format as specified in SDS section 14, including:
- `type`: URI identifying the error class (RFC 9110 section for 404)
- `title`: Short human-readable summary ("Not Found")
- `detail`: Detailed explanation including the ticket ID that was searched

This structured error response ensures both human users and AI agents consuming the API can reliably parse failure reasons. The `[ApiController]` attribute on the controller automatically serializes ProblemDetails objects to JSON in the response body.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Return HTTP 200 with Full Ticket Detail

- Step 5. Complete the `GetTicketById` method by returning the ticket data wrapped in an `Ok()` result helper after the null check:

```csharp
    if (ticket == null)
    {
        return NotFound(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                Title = "Not Found",
                Detail = $"Ticket with ID {id} not found"
            });
    }

    return Ok(ticket);
}
```

The `Ok(ticket)` call creates an `OkObjectResult` with HTTP status code 200. ASP.NET Core's JSON serialization (System.Text.Json) will automatically serialize the `TicketDetailDto` to a JSON object matching the SDS section 6.1 response format:

```json
{
  "id": 1,
  "status": "Draft",
  "name": "Example Ticket",
  "description": "...",
  "implementationSteps": [{"id": 1, "content": "...", "requiredSkills": "..."}],
  "validationSteps": [{"id": 2, "content": "...", "requiredSkills": null}],
  "dependsOnIds": [3, 5],
  "createdAt": "2026-07-28T10:00:00Z",
  "updatedAt": "2026-07-28T10:00:00Z"
}
```

The `[ApiController]` attribute ensures proper JSON serialization behavior, including camelCase property naming when configured in `JsonOptions`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Verify Build Succeeds

- Step 6. Build the Api project to confirm the endpoint compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `GetTicketById` method references `_ticketService.GetByIdAsync(id)` which is defined in the `ITicketService` interface (created in PH6-T01). Since PH7-T04 depends on PH7-T03, and PH7-T03 depends on PH7-T02, and those depend on PH6-T13 (which registers ITicketService), the service interface should be available at compile time. The `TicketDetailDto` type must also be present from Phase 3 (PH3-T06).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm the `GetTicketById` method exists with `[HttpGet("{id}")]`, accepts an integer path parameter, delegates to `_ticketService.GetByIdAsync(id)`, returns `NotFound()` with ProblemDetails when ticket is null, and returns `Ok(ticket)` on success.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and send a GET request to `/api/tickets/99999` (a non-existent ID) — verify it returns HTTP 404 with ProblemDetails JSON containing `type`, `title`, and `detail` fields.
- Verification Step 4. After creating at least one ticket (via database seed, another endpoint, or direct DB insertion), call `GET /api/tickets/{valid_id}` and confirm the response is HTTP 200 with a complete TicketDetailDto including ImplementationSteps, ValidationSteps, DependsOnIds, CreatedAt, and UpdatedAt fields.
- Verification Step 5. Check Swagger UI at `/swagger` — the GET /api/tickets/{id} endpoint should appear under TicketsController with parameter description for `id`, response schemas for both 200 (TicketDetailDto) and 404 (ProblemDetails).

## Depends On
PH7-T03 (GET /api/tickets list endpoint implemented), PH6-T13 (ITicketService registered in DI container — GetByIdAsync must be available)

## References
- [ASP.NET Core route parameter binding](https://learn.microsoft.com/aspnet/core/mvc/controllers/routing#route-template-reference-guide) - Official guide on path parameter binding with `[HttpGet("{id}")]` and URL routing templates
- [ProblemDetails in ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/problem-details) - Documentation on RFC 7807 ProblemDetails support and the `NotFound()` helper method
- [HTTP status codes for REST APIs](https://tools.ietf.org/html/rfc9110#section-15.5) - RFC 9110 defining standard HTTP status semantics including 404 Not Found
- Consideration: The 404 response includes the requested ticket ID in the `detail` field for debugging purposes. In production, consider whether exposing internal IDs in error messages is acceptable (for this system with no authentication, it is).
- Evaluation: ProblemDetails is constructed inline rather than using a helper factory method because the 404 case is simple and localized to this single endpoint. A global error handler (PH7-T08) will handle unhandled exceptions; this endpoint handles the expected "not found" business case explicitly for clarity.

## Technology
C#, .NET 10, ASP.NET Core MVC, ApiController, Entity Framework Core, SQLite, Azure Aspire, ProblemDetails (RFC 7807), Swagger/OpenAPI
