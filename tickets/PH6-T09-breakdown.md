# Implement ChangeStatusAsync with Config-Driven Validation

## Ticket ID
PH6-T09

## Ticket Title
Implement `ChangeStatusAsync` in `TicketService` with Configuration-Driven Status Transition Validation That Rejects Invalid State Changes

## Description & Scope

Implement the `ChangeStatusAsync` method in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to change a ticket's status by validating the proposed transition against rules loaded from configuration. This method will:

1. Look up the target ticket by ID from `_context.Tickets`
2. Load valid transitions from `TicketWorkflowConfig.Transitions` (registered via DI in PH5-T03)
3. Validate that the current-to-new status transition is allowed by checking against the configured transition rules
4. If the transition is invalid, throw an `InvalidOperationException` with a descriptive error message explaining why
5. If the transition is valid, update the ticket's Status property and UpdatedAt timestamp, then call `SaveChangesAsync`

This ticket bridges PH6-T08 (delete with dependent check) and PH6-T10 (GetAll summary listing). The core mechanism is config-driven validation — status values and allowed transitions are defined in `appsettings.json`, not hardcoded enums. This allows workflow changes without recompilation per SDS section 11.1.

**In Scope:**
- Implement `ChangeStatusAsync(int id, string newStatus, CancellationToken ct = default)` returning `Task<TicketDetailDto>` in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs)
- Query `_context.Tickets` to verify the target ticket exists; throw if not found
- Access `TicketWorkflowConfig` via DI (`IOptions<TicketWorkflowConfig>`) injected in PH6-T02
- Validate that `newStatus` is a valid configured status value (exists in `ValidStatuses`)
- Validate that the transition from current status to new status exists in `Transitions` list
- On invalid transition, throw `InvalidOperationException` with descriptive message listing valid transitions for the current state
- On valid transition, update ticket.Status and ticket.UpdatedAt, then call `SaveChangesAsync`
- Return the updated ticket as a `TicketDetailDto`

**Out of Scope:**
- Status change API endpoint implementation (covered by PH7-T06 partial update or a dedicated PATCH endpoint)
- MCP ChangeStatus tool implementation (covered by PH8-T09)
- Unit tests as a separate deliverable (can be added alongside implementation but are not the primary focus)

## Implementation Steps

### Phase 1: Inject TicketWorkflowConfig into TicketService Constructor

- Step 1. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add a private field for accessing workflow configuration and inject it via DI in the constructor. Add this using directive at the top of the file if not already present:

```csharp
using Microsoft.Extensions.Options;
using SimpleTicketSystem.Api.Config;
```

Then add the private field to [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs):

```csharp
private readonly TicketWorkflowConfig _workflowConfig;
```

And update the constructor of [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to accept and store `IOptions<TicketWorkflowConfig>`:

```csharp
public TicketService(AppDbContext context, IOptions<TicketWorkflowConfig> workflowConfig)
{
    _context = context;
    _workflowConfig = workflowConfig.Value;
}
```

This ensures the service can access status transition rules at runtime. The `TicketWorkflowConfig` is registered in DI by PH5-T03 via `builder.Services.Configure<TicketWorkflowConfig>()`. Using `IOptions<T>` provides cached configuration that reads from `appsettings.json` at startup and does not need to be re-read on each call.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement ChangeStatusAsync - Ticket Lookup and Existence Check

- Step 2. In [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs), add the `ChangeStatusAsync` method implementing the signature declared in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). First, query for the target ticket by ID and verify it exists:

```csharp
public async Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus, CancellationToken ct = default)
{
    // Find the ticket to update
    var ticket = await _context.Tickets
        .FirstOrDefaultAsync(t => t.Id == id, ct);

    if (ticket == null)
    {
        throw new KeyNotFoundException($"Ticket with ID {id} not found.");
    }

    // --- Status transition validation continues in next step ---

    return MapToDetailDto(ticket);
}
```

This initial lookup uses `FirstOrDefaultAsync` for efficient single-entity retrieval. If the ticket does not exist, a `KeyNotFoundException` is thrown — this will be caught by the global ProblemDetails error handler (PH7-T08) and mapped to a 404 Not Found response per SDS section 14. The method returns `TicketDetailDto` containing the updated ticket data with refreshed UpdatedAt timestamp after a successful transition.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Validate New Status is a Configured Valid Value

- Step 3. Inside [`TicketService.ChangeStatusAsync`](SimpleTicketSystem.Api/Services/TicketService.cs), after confirming the ticket exists, first validate that the requested `newStatus` value is one of the configured valid statuses from `_workflowConfig.ValidStatuses`. Add this code block between the existence check and the transition validation:

```csharp
// Validate that newStatus is a recognized status value
if (_workflowConfig.ValidStatuses == null || !_workflowConfig.ValidStatuses.Contains(newStatus, StringComparer.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        $"Invalid status '{newStatus}'. Valid statuses are: {string.Join(", ", _workflowConfig.ValidStatuses ?? Array.Empty<string>())}");
}
```

This check ensures that the requested target status is a recognized value defined in configuration. Using `StringComparer.OrdinalIgnoreCase` provides case-insensitive matching for robustness — if someone sends `"completed"` instead of `"Completed"`, it still resolves correctly. If the new status is not in the valid list, an `InvalidOperationException` is thrown with a descriptive message listing all valid statuses. This exception will be caught by the global ProblemDetails handler (PH7-T08) and mapped to a 400 Bad Request response per SDS section 14.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Validate Status Transition Against Configured Rules

- Step 4. After confirming the new status is valid, check whether the transition from the current ticket status to the new status is allowed by looking up a matching rule in `_workflowConfig.Transitions`. Add this code block after the status validity check:

```csharp
// Validate that the transition from current status to new status is allowed
var allowedTransition = _workflowConfig.Transitions?.FirstOrDefault(
    t => string.Equals(t.From, ticket.Status, StringComparison.OrdinalIgnoreCase) &&
         string.Equals(t.To, newStatus, StringComparison.OrdinalIgnoreCase));

if (allowedTransition == null)
{
    // Find all valid transitions from the current status for a helpful error message
    var validTransitions = _workflowConfig.Transitions?
        .Where(t => string.Equals(t.From, ticket.Status, StringComparison.OrdinalIgnoreCase))
        .Select(t => t.To)
        .ToList() ?? new List<string>();

    throw new InvalidOperationException(
        $"Cannot transition ticket from '{ticket.Status}' to '{newStatus}'. " +
        (validTransitions.Count > 0
            ? $"Valid transitions: {string.Join(", ", validTransitions)}."
            : "Ticket is in final state with no further transitions allowed."));
}
```

This lookup searches the configured `Transitions` list for a rule matching the current-to-new status pair. If no matching transition exists, an error is thrown that includes all valid target statuses from the current state — providing actionable feedback to the caller. For example, if a ticket in `"Completed"` status attempts to change to `"Draft"`, the message reads: "Cannot transition ticket from 'Completed' to 'Draft'. Ticket is in final state with no further transitions allowed." This matches the error format shown in SDS section 14's ProblemDetails example for invalid status transitions.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Apply Status Change and Persist

- Step 5. After confirming the transition is valid, update the ticket entity with the new status and refresh the UpdatedAt timestamp, then persist the change. Add this code at the end of [`TicketService.ChangeStatusAsync`](SimpleTicketSystem.Api/Services/TicketService.cs) before returning:

```csharp
// Apply the status change
ticket.Status = newStatus;
ticket.UpdatedAt = DateTimeOffset.UtcNow;

await _context.SaveChangesAsync(ct);

return MapToDetailDto(ticket);
```

Setting `ticket.Status` to the new value and updating `ticket.UpdatedAt` ensures the audit timestamp reflects this modification per SDS section 11.5. The `SaveChangesAsync` call commits the change atomically at the database level via SQLite's implicit transaction. After persistence, the updated ticket is mapped to a `TicketDetailDto` for return to the caller (controller or MCP tool).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Verify Interface Compliance and Build

- Step 6. Verify that the `ChangeStatusAsync` method signature in [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) matches the declaration in [`ITicketService`](SimpleTicketSystem.Api/Services/ITicketService.cs). The interface should include (as declared in PH6-T01):

```csharp
Task<TicketDetailDto> ChangeStatusAsync(int id, string newStatus, CancellationToken ct = default);
```

If the skeleton implementation from PH6-T02 included a placeholder body like `throw new NotImplementedException()`, replace it with the complete implementation from Steps 2-5 above. Build the project to confirm zero compilation errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

This step ensures interface compliance and that the method is callable from controllers (PH7-T06) and MCP tools (PH8-T09).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

## Verification

- Verification Step 1. Build the API project and confirm zero compilation errors by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`
- Verification Step 2. Inspect [`TicketService`](SimpleTicketSystem.Api/Services/TicketService.cs) to confirm `ChangeStatusAsync` contains: (a) ticket existence check with `KeyNotFoundException`, (b) valid status value check against `_workflowConfig.ValidStatuses`, (c) transition rule lookup in `_workflowConfig.Transitions`, (d) `InvalidOperationException` when transition is invalid, and (e) status update + UpdatedAt refresh followed by `SaveChangesAsync`
- Verification Step 3. Start the API via AppHost (`dotnet run --project SimpleTicketSystem.AppHost`) and test a valid transition: create a ticket in Draft status, then call the change-status logic to move it to Ready — expect success with updated TicketDetailDto returned
- Verification Step 4. Test an invalid transition: attempt to change a Completed ticket back to Draft — expect a 400 response with ProblemDetails containing "Cannot transition ticket from 'Completed' to 'Draft'. Ticket is in final state..."
- Verification Step 5. Test an unrecognized status value: attempt to set status to `"Archived"` (not in ValidStatuses) — expect a 400 response listing the valid statuses

## Depends On
PH6-T08 (DeleteTicketAsync with dependent check — establishes the service layer patterns for ticket lookup, error handling, and SaveChangesAsync usage applied here)

## References
- [System Design Specification - Section 11.1: Ticket Status Transitions](system_design_specification.md#ticket-status-transitions) - Defines valid status workflow (Draft → Ready → InProgress → Completed), reverse transitions not allowed, config-driven rules
- [System Design Specification - Error Responses for Invalid Status Transition](system_design_specification.md#error-handling-strategy) - 400 Bad Request with ProblemDetails containing descriptive error explaining why transition is invalid
- [Microsoft Learn - Options pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options?view=aspnetcore-10.0) - Documentation for `IOptions<T>` providing cached configuration access
- Consideration: Status comparison uses case-insensitive matching (`StringComparer.OrdinalIgnoreCase`) to prevent failures from casing differences between API input and config values, since status strings are loaded from JSON configuration which may have different casing conventions than API request payloads
- Evaluation: Config-driven validation (reading transitions from `appsettings.json` via `TicketWorkflowConfig`) is preferred over hardcoded enums because it allows workflow changes without recompilation — operators can add new statuses or transition rules by editing configuration alone

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, IOptions<T> Pattern, Configuration Binding
