# Implement DELETE /api/tickets/{id}

## Ticket ID
PH7-T07

## Ticket Title
Implement the `DELETE /api/tickets/{id}` Endpoint in TicketsController for Deleting Existing Tickets with Dependent Validation

## Description & Scope

Implement the HTTP DELETE endpoint at `/api/tickets/{id}` within the `TicketsController` class. This endpoint accepts a ticket ID from the route, validates that the target ticket exists (returning 404 ProblemDetails if not found), checks for reverse dependency references via the service layer to prevent deletion of tickets that other tickets depend on (returning 400 ProblemDetails if dependents exist), and delegates to `ITicketService.DeleteAsync(id)` to perform the atomic deletion. On success, the endpoint returns HTTP 204 No Content with an empty response body. The deletion triggers EF Core cascade delete for associated steps in the `Steps` table and removes all entries from the `TicketDependencies` junction table referencing this ticket as source or target.

**In Scope:**
- Add `[HttpDelete("{id}")]` action method to `TicketsController` for deleting an existing ticket by ID
- Validate that the target ticket exists (return 404 ProblemDetails if not found)
- Delegate to `ITicketService.DeleteAsync(id)` which performs dependent check and deletion within a transaction
- Return HTTP 204 No Content with empty body on successful deletion
- Handle service-layer exceptions (e.g., dependents exist, ticket not found) as appropriate ProblemDetails error responses (404 for missing tickets, 400 for business rule violations like existing dependents)
- Add XML documentation comments for Swagger integration documenting the endpoint behavior including cascade delete semantics
- Verify the endpoint compiles and responds correctly

**Out of Scope:**
- Implementing service layer method `DeleteAsync` — covered by PH6-T08 (dependent check implementation)
- Global error handler middleware (covered by PH7-T08)
- Soft delete / archival logic — tickets are hard-deleted with cascade removal of steps and dependencies

## Implementation Steps

### Phase 1: Verify Prerequisites and Using Directives

- Step 1. Confirm that the controller file exists at `SimpleTicketSystem.Api/Controllers/TicketsController.cs` with the existing endpoints from PH7-T02 through PH7-T06 already implemented. Verify that required using directives are present:
  - `using Microsoft.AspNetCore.Mvc;` — provides `[HttpDelete]`, `ProblemDetails` helpers, and `NoContent()` result factory
  - `using SimpleTicketSystem.Api.Dtos;` — provides DTO types (not directly needed for DELETE but already imported)

If PH7-T02 through PH7-T06 completed successfully, these should already be in place. Confirm their presence before proceeding to avoid duplicate imports or missing types.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define DELETE /api/tickets/{id} Action Method Signature

- Step 2. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the `[HttpDelete("{id}")]` action method that accepts a ticket ID from the route:

```csharp
/// <summary>
/// DELETE /api/tickets/{id} — Delete an existing ticket by ID. Cascade deletes associated steps and dependency records.
/// </summary>
/// <param name="id">The ID of the ticket to delete.</param>
/// <returns>204 No Content on success; 404 if ticket not found; 400 if other tickets depend on this one.</returns>
/// <response code="204">Ticket and associated data deleted successfully.</response>
/// <response code="400">Cannot delete — other tickets depend on this ticket.</response>
/// <response code="404">Ticket not found.</response>
[HttpDelete("{id}")]
public async Task<IActionResult> DeleteTicket(int id)
{
}
```

The `[HttpDelete("{id}")]` attribute maps HTTP DELETE requests with a path parameter to this method. Combined with the controller-level `[Route("api/tickets")]`, this responds to `DELETE /api/tickets/{id}`. The `{id}` route parameter is bound from the URL path and passed as an integer.

The return type is `IActionResult` (not `ActionResult<T>`) because DELETE returns 204 No Content with no body on success, so there is no typed response object to serialize. This follows ASP.NET Core conventions for resource deletion endpoints.

The XML documentation comments (`/// <summary>`, `/// <response>`) are picked up by Swagger/OpenAPI to generate rich endpoint documentation. The summary explicitly states cascade delete behavior so API consumers understand that steps and dependency records are removed automatically.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Check Ticket Existence Before Deletion

- Step 3. Inside the method body of `DeleteTicket` in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, first verify that the target ticket exists by calling the service layer's `GetByIdAsync`:

```csharp
[HttpDelete("{id}")]
public async Task<IActionResult> DeleteTicket(int id)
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

Before attempting deletion, we verify the ticket exists. The `GetByIdAsync` method (implemented in PH6-T02) returns a `TicketDetailDto` or `null`. When the ticket does not exist, we return HTTP 404 with a ProblemDetails response following RFC 7807 format as specified in SDS section 14:
- `type`: URI identifying the error class (RFC 9110 section for 404)
- `title`: Short human-readable summary ("Not Found")
- `detail`: Detailed explanation including the ticket ID that was not found

This early existence check ensures we return a proper 404 before delegating to the delete service method, which may throw exceptions for business rule violations. It also provides a clear, structured error response rather than letting a null reference propagate as an unhandled 500 error.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Call Service Layer to Perform Deletion with Dependent Validation

- Step 4. After confirming the ticket exists in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, call `_ticketService.DeleteAsync(id)` to perform the deletion and handle business rule exceptions:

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
        await _ticketService.DeleteAsync(id);
    }
```

The `DeleteAsync` method (implemented in the service layer per PH6-T08) performs:
- Reverse dependency check: queries `TicketDependencies` for entries where this ticket is the target (i.e., other tickets depend on it), and rejects deletion if any exist
- Atomic deletion within a transaction boundary: removes the ticket, cascade-deletes associated steps via EF Core configuration, and removes all dependency records from `TicketDependencies` where this ticket is either source or target

If the dependent check fails, the service layer throws an exception (e.g., `InvalidOperationException`). The try-catch block captures these exceptions so they can be mapped to structured ProblemDetails responses rather than raw 500 errors.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Handle Service Layer Business Rule Errors and Return Success Response

- Step 5. Complete the `DeleteTicket` method in `SimpleTicketSystem.Api/Controllers/TicketsController.cs` by adding a catch block for business rule violations and returning 204 No Content on success:

```csharp
    try
    {
        await _ticketService.DeleteAsync(id);

        return NoContent();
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

On success, the `NoContent()` helper creates an empty response with HTTP status code 204 No Content. Per REST conventions and SDS section 6.1, successful DELETE operations return no body — just the 204 status code indicating the resource was removed. The cascade delete of steps and dependency records is handled automatically by EF Core within the service layer transaction.

When the service layer throws an exception (e.g., for dependent tickets existing), the catch block converts it to a 400 ProblemDetails response. The `Detail` field uses `ex.Message` which should contain a descriptive error message from the service layer explaining what went wrong (e.g., "Cannot delete ticket: other tickets depend on this one").

This ensures that business rule violations are returned as structured, machine-readable 400 errors rather than unstructured 500 server errors. The `[ApiController]` attribute automatically serializes ProblemDetails to JSON in the response body.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Verify Build Succeeds

- Step 6. Build the Api project to confirm the endpoint compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `DeleteTicket` method references `_ticketService.DeleteAsync(id)` which is defined in the `ITicketService` interface (created in PH6-T01). Since PH7-T07 depends on PH7-T06, and those depend on PH6-T13 (which registers ITicketService), the service interface should be available at compile time.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm the `DeleteTicket` method exists with `[HttpDelete("{id}")]`, accepts `int id` from route, checks ticket existence returning 404 ProblemDetails, delegates to `_ticketService.DeleteAsync(id)`, returns `NoContent()` on success, and returns `BadRequest()` with ProblemDetails on service-layer exceptions.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and send a DELETE request to `/api/tickets/99999` (non-existent ID) — verify it returns HTTP 404 with ProblemDetails JSON containing "Not Found" title and descriptive detail message.
- Verification Step 4. Create two tickets via POST where Ticket B depends on Ticket A, then send a DELETE request to `/api/tickets/{id}` for Ticket A — verify it returns HTTP 400 with ProblemDetails explaining that other tickets depend on this one. Confirm Ticket A still exists in the database (deletion was blocked).
- Verification Step 5. Create an independent ticket (no dependencies) via POST, then send a DELETE request to `/api/tickets/{id}` — verify it returns HTTP 204 No Content with empty body. Confirm the ticket and its associated steps are removed from the SQLite database by querying directly or calling GET /api/tickets/{id} which should return 404.
- Verification Step 6. Check Swagger UI at `/swagger` — the DELETE /api/tickets/{id} endpoint should appear under TicketsController with response schemas for both 204 (No Content) and error responses (400/404 ProblemDetails). The summary description must mention cascade delete behavior.

## Depends On
PH7-T06 (PUT /api/tickets/{id} endpoint implemented — establishes controller pattern and service delegation flow), PH6-T13 (ITicketService registered in DI container — DeleteAsync must be available)

## References
- [ASP.NET Core DELETE endpoints](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/delete-endpoints) - Official guide on creating DELETE endpoints with path parameters and 204 No Content responses
- [ProblemDetails in ASP.NET Core](https://learn.microsoft.org/aspnet/core/web-api/minimal-apis/problem-details) - Documentation on RFC 7807 ProblemDetails support and error response formatting
- [HTTP status codes for REST APIs](https://tools.ietf.org/html/rfc9110#section-15.5) - RFC 9110 defining standard HTTP status semantics including 204 No Content, 400 Bad Request, and 404 Not Found
- [EF Core cascade delete configuration](https://learn.microsoft.com/ef/core/saving/relationships-cascade#cascade-deletes) - Documentation on configuring cascade delete behavior for one-to-many relationships in EF Core
- Consideration: The DELETE endpoint performs a two-step validation (existence check then dependent check). An alternative would be to delegate both checks entirely to the service layer and let it return structured error codes. However, separating existence check at the controller level provides cleaner HTTP semantics — 404 for resource not found vs 400 for business rule violation. This separation also matches the pattern established by PH7-T04 (GET detail) and PH7-T06 (PUT update).
- Evaluation: Using `NoContent()` rather than `Ok()` for successful DELETE follows REST conventions where deleted resources should not return a body. Some APIs return 200 OK with the deleted resource representation, but this adds unnecessary payload and the ticket is no longer accessible after deletion.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, ProblemDetails, Azure Aspire
