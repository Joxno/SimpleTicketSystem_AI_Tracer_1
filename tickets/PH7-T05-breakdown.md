# Implement POST /api/tickets (Create)

## Ticket ID
PH7-T05

## Ticket Title
Implement the `POST /api/tickets` Endpoint in TicketsController for Creating New Tickets

## Description & Scope

Implement the HTTP POST endpoint at `/api/tickets` within the `TicketsController` class. This endpoint accepts a JSON body conforming to `CreateTicketRequestDto`, validates model state (Name required, max lengths enforced), delegates to `ITicketService.CreateAsync()` to persist the new ticket with steps and dependencies, and returns an HTTP 201 Created response with the full `TicketDetailDto` object including assigned ID, audit timestamps, and all populated fields. On validation failure or business rule violation (e.g., invalid dependency IDs, circular dependency), the endpoint returns HTTP 400 with a ProblemDetails error response containing field-level errors or descriptive detail messages.

This ticket implements only the ticket creation endpoint — list/detail is covered by PH7-T03/PH7-T04, update/delete are covered by subsequent tickets (PH7-T06 through PH7-T07).

**In Scope:**
- Add `[HttpPost]` action method to `TicketsController` for creating a new ticket
- Accept `CreateTicketRequestDto` via `[FromBody]` binding
- Validate model state using ASP.NET Core's built-in validation (`ModelState.IsValid`)
- Return HTTP 400 with ProblemDetails containing field-level errors on model validation failure
- Delegate to `ITicketService.CreateAsync(dto)` to create the ticket
- Return HTTP 201 Created with the full `TicketDetailDto` object and a Location header pointing to the new ticket's URL
- Handle service-layer exceptions (e.g., invalid dependency IDs, circular dependencies) as 400 ProblemDetails
- Add XML documentation comments for Swagger integration
- Verify the endpoint compiles and responds correctly

**Out of Scope:**
- Implementing service layer method `CreateAsync` — covered by PH6-T03 through PH6-T05 (basic flow, dependency validation, circular detection)
- Adding custom validation attributes beyond what's already on `CreateTicketRequestDto` (Name `[Required]`, `[MaxLength(200)]`)
- Global error handler middleware (covered by PH7-T08)

## Implementation Steps

### Phase 1: Verify Prerequisites and Using Directives

- Step 1. Confirm that the controller file exists at `SimpleTicketSystem.Api/Controllers/TicketsController.cs` from PH7-T02 with the `[ApiController]`, `[Route("api/tickets")]` attributes, and injected `_ticketService` field of type `ITicketService`. Verify that required using directives are present:
  - `using Microsoft.AspNetCore.Mvc;` — provides `[HttpPost]`, `[FromBody]`, `CreatedAtAction`, `ProblemDetails` helpers
  - `using SimpleTicketSystem.Api.Dtos;` — provides `CreateTicketRequestDto` and `TicketDetailDto` types

If PH7-T02 through PH7-T04 completed successfully, these should already be in place. Confirm their presence before proceeding to avoid duplicate imports or missing types.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define POST /api/tickets Action Method Signature

- Step 2. Inside the `TicketsController` class body in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add the `[HttpPost]` action method that accepts a `CreateTicketRequestDto` from the request body:

```csharp
/// <summary>
/// POST /api/tickets — Create a new ticket with specified details.
/// </summary>
/// <param name="dto">Ticket creation data including name, description, steps, and dependencies.</param>
/// <returns>The created TicketDetailDto with assigned ID and audit timestamps.</returns>
/// <response code="201">Returns the newly created ticket with full details.</response>
/// <response code="400">Invalid input data or business rule violation (e.g., invalid dependencies, circular dependency).</response>
[HttpPost]
public async Task<ActionResult<TicketDetailDto>> CreateTicket([FromBody] CreateTicketRequestDto dto)
{
}
```

The `[HttpPost]` attribute maps HTTP POST requests to this method. Combined with the controller-level `[Route("api/tickets")]`, this responds to `POST /api/tickets`. The `[FromBody]` attribute tells ASP.NET Core to deserialize the JSON request body into a `CreateTicketRequestDto` object using System.Text.Json.

The XML documentation comments (`/// <summary>`, `/// <response>`) are picked up by Swagger/OpenAPI to generate rich endpoint documentation with expected HTTP status codes and descriptions. The return type `ActionResult<TicketDetailDto>` allows returning either the created data (via `CreatedAtAction()`) or an error response (via `BadRequest()`).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Validate Model State and Return Field-Level Errors

- Step 3. Inside the method body of `CreateTicket` in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, check model state validity before delegating to the service layer:

```csharp
[HttpPost]
public async Task<ActionResult<TicketDetailDto>> CreateTicket([FromBody] CreateTicketRequestDto dto)
{
    if (!ModelState.IsValid)
    {
        return BadRequest(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Title = "Bad Request",
                Detail = "One or more validation errors occurred.",
                Extensions =
                {
                    ["errors"] = ModelStateErrors()
                }
            });
    }
}
```

The `[ApiController]` attribute on the controller automatically validates model state before the method body executes. ASP.NET Core's model binding checks:
- `Name` is required (enforced by `[Required]` on `CreateTicketRequestDto`) and max 200 characters (enforced by `[MaxLength(200)]`)
- Step Content fields are non-null and non-empty (if validation attributes exist on `StepInputDto`)

When model state is invalid, the `BadRequest()` helper creates an `ObjectResult` with HTTP status code 400. The ProblemDetails object follows RFC 7807 format as specified in SDS section 14:
- `type`: URI identifying the error class (RFC 9110 section for 400)
- `title`: Short human-readable summary ("Bad Request")
- `detail`: Detailed explanation of what went wrong
- `errors` (extension): Dictionary mapping property names to arrays of error messages, providing field-level validation detail

The `ModelStateErrors()` helper method extracts the ModelState dictionary into a clean format suitable for JSON serialization. This structured error response ensures both human users and AI agents consuming the API can reliably parse which fields failed validation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Call Service Layer to Create Ticket

- Step 4. After model state validation in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, call `_ticketService.CreateAsync(dto)` to create the ticket and handle business rule exceptions:

```csharp
    if (!ModelState.IsValid)
    {
        return BadRequest(
            new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Title = "Bad Request",
                Detail = "One or more validation errors occurred.",
                Extensions =
                {
                    ["errors"] = ModelStateErrors()
                }
            });
    }

    try
    {
        var ticket = await _ticketService.CreateAsync(dto);
    }
```

The `CreateAsync` method (implemented in the service layer per PH6-T03 through PH6-T05) performs:
- Basic creation with steps and audit timestamps
- Dependency validation (verifying DependsOnIds reference existing tickets)
- Circular dependency detection via graph traversal within a transaction boundary

If any business rule is violated, the service layer throws an exception (e.g., `InvalidOperationException` for circular dependencies, or returns a specific error type). The try-catch block captures these exceptions so they can be mapped to structured ProblemDetails responses rather than raw 500 errors.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Handle Service Layer Business Rule Errors

- Step 5. After calling the service layer in `SimpleTicketSystem.Api/Controllers/TicketsController.cs`, add a catch block to handle business rule violations from the service and return them as 400 ProblemDetails:

```csharp
    try
    {
        var ticket = await _ticketService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetTicketById),
            new { id = ticket.Id },
            ticket);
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
```

When the service layer throws an exception (e.g., for circular dependency detection, invalid dependency IDs, or step content validation), the catch block converts it to a 400 ProblemDetails response. The `Detail` field uses `ex.Message` which should contain a descriptive error message from the service layer explaining what went wrong (e.g., "Circular dependency detected: Ticket A → Ticket B → Ticket A").

This ensures that business rule violations are returned as structured, machine-readable 400 errors rather than unstructured 500 server errors. The `[ApiController]` attribute automatically serializes ProblemDetails to JSON in the response body.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Return HTTP 201 Created with Location Header

- Step 6. Complete the `CreateTicket` method by returning the created ticket wrapped in a `CreatedAtAction()` result helper on success:

```csharp
        var ticket = await _ticketService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetTicketById),
            new { id = ticket.Id },
            ticket);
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

The `CreatedAtAction` helper creates an `ObjectResult` with HTTP status code 201 Created and includes a `Location` header pointing to the URL of the newly created resource. The parameters are:
- Action name: `nameof(GetTicketById)` — references the GET detail endpoint for retrieving this ticket
- Route values: `new { id = ticket.Id }` — populates the `{id}` route parameter
- Value: `ticket` — the full TicketDetailDto serialized as JSON in the response body

This follows REST best practices where POST responses include a Location header enabling clients to retrieve the created resource. The response body matches the SDS section 6.1 format for the create endpoint (201 Created):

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

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 7: Verify Build Succeeds

- Step 7. Build the Api project to confirm the endpoint compiles cleanly with no errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `CreateTicket` method references `_ticketService.CreateAsync(dto)` which is defined in the `ITicketService` interface (created in PH6-T01). Since PH7-T05 depends on PH7-T04, and those depend on PH6-T13 (which registers ITicketService), the service interface should be available at compile time. The `CreateTicketRequestDto` type must also be present from Phase 3 (PH3-T07) and `TicketDetailDto` from PH3-T06.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Controllers/TicketsController.cs` to confirm the `CreateTicket` method exists with `[HttpPost]`, accepts `CreateTicketRequestDto` via `[FromBody]`, validates ModelState, delegates to `_ticketService.CreateAsync(dto)`, returns `CreatedAtAction()` on success with a Location header, and returns `BadRequest()` with ProblemDetails on both model validation failure and service-layer exceptions.
- Verification Step 3. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode and send a POST request to `/api/tickets` with an empty body — verify it returns HTTP 400 with ProblemDetails JSON containing field-level errors for the missing required Name field.
- Verification Step 4. Send a valid POST request to `/api/tickets` with `{"name": "Test Ticket", "description": "A test ticket"}` — verify it returns HTTP 201 Created with a complete TicketDetailDto including assigned Id, default Status ("Draft"), CreatedAt, and UpdatedAt fields. Confirm the Location header points to `/api/tickets/{id}`.
- Verification Step 5. Send a POST request with invalid dependency IDs (e.g., `{"name": "Test", "dependsOnIds": [99999]}`) — verify it returns HTTP 400 with ProblemDetails containing a descriptive error about non-existent ticket references.
- Verification Step 6. Check Swagger UI at `/swagger` — the POST /api/tickets endpoint should appear under TicketsController with request body schema (CreateTicketRequestDto), response schemas for both 201 (TicketDetailDto) and 400 (ProblemDetails).

## Depends On
PH7-T04 (GET /api/tickets/{id} detail endpoint implemented — `GetTicketById` action must exist for `CreatedAtAction` reference), PH6-T13 (ITicketService registered in DI container — CreateAsync must be available)

## References
- [ASP.NET Core POST endpoints](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/post-endpoints) - Official guide on creating POST endpoints with request body binding and 201 Created responses
- [CreatedAtAction in ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/basic-http-operations#create-and-return-a-new-resource) - Documentation on the `CreatedAtAction` helper for returning Location headers with created resources
- [ProblemDetails in ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/minimal-apis/problem-details) - Documentation on RFC 7807 ProblemDetails support and model validation error formatting
- [HTTP status codes for REST APIs](https://tools.ietf.org/html/rfc9110#section-15.5) - RFC 9110 defining standard HTTP status semantics including 201 Created and 400 Bad Request
- Consideration: The service layer may throw exceptions for business rule violations (circular dependencies, invalid dependency IDs). These are caught in the controller and mapped to 400 ProblemDetails. An alternative approach would be to return a result pattern (`Result<T>`) from the service instead of throwing exceptions, but exception-based error handling is simpler for this system's scale.
- Evaluation: ModelState validation errors are returned with an `errors` extension dictionary in ProblemDetails format rather than using ASP.NET Core's built-in `ModelStateToProblemDetails()` helper. This gives explicit control over the error structure and ensures consistency with other endpoints that manually construct ProblemDetails responses.

## Technology
C#, .NET 10, ASP.NET Core MVC, ApiController, Entity Framework Core, SQLite, Azure Aspire, ProblemDetails (RFC 7807), Swagger/OpenAPI
