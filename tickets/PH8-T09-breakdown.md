# Implement ChangeStatus MCP Tool

## Ticket ID
PH8-T09

## Ticket Title
Complete the `ChangeStatus` MCP Tool Method with Proper Exception Handling, Service Return Type Alignment, and End-to-End Verification

## Description & Scope

Complete the implementation of the `ChangeStatus` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. The skeleton method was defined in PH8-T04 but contains a return type mismatch: it calls `_ticketService.ChangeStatusAsync(ticketId, newStatus)` and checks `result == null`, yet the actual service interface (PH6-T09) returns `Task<TicketDetailDto>` — not a nullable reference. The service throws exceptions on failure conditions (`KeyNotFoundException` for non-existent tickets, `InvalidOperationException` for invalid status transitions).

This ticket resolves that mismatch by rewriting the method body to properly handle exceptions thrown by the service layer using try/catch error handling, and return the updated ticket data or structured error objects compatible with the MCP protocol. The ChangeStatus tool provides the primary status transition path for AI agents interacting with the system via MCP.

**In Scope:**
- Fix the `ChangeStatus` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to align with the actual service return type (`Task<TicketDetailDto>`) from PH6-T09
- Add proper exception handling for `KeyNotFoundException` (ticket not found) and `InvalidOperationException` (invalid status or invalid transition), returning structured error objects
- Return the updated ticket as a `TicketDetailDto` on successful status change
- Verify end-to-end by invoking the ChangeStatus tool through the `/mcp` endpoint

**Out of Scope:**
- Implementing other MCP tools (ReadTicket, CreateTicket, UpdateTicket, DeleteTicket, SearchForTicket — covered in PH8-T05 through PH8-T08, PH8-T10)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Fix ChangeStatus Method Body to Align with Service Return Type

- Step 1. Replace the existing `ChangeStatus` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to correctly handle the `Task<TicketDetailDto>` return type from `_ticketService.ChangeStatusAsync(ticketId, newStatus)`. The current skeleton incorrectly assumes a nullable result and checks `result == null`, but the service returns a non-nullable `TicketDetailDto` or throws exceptions on failure. Rewrite the method with proper try/catch error handling:

```csharp
/// <summary>
/// Changes the status of an existing ticket. Returns descriptive errors for invalid transitions.
/// </summary>
[McpServerTool]
[Description("Change the status of an existing ticket")]
public async Task<object?> ChangeStatus(
    [Description("The ID of the ticket to update")] int ticketId,
    [Description("New status value (must be a valid configured status)")] string newStatus)
{
    try
    {
        var result = await _ticketService.ChangeStatusAsync(ticketId, newStatus);
        return MapToTicketDetailDto(result);
    }
    catch (KeyNotFoundException ex)
    {
        return new { error = true, message = ex.Message };
    }
    catch (InvalidOperationException ex)
    {
        return new { error = true, message = ex.Message };
    }
}
```

The service layer (`ChangeStatusAsync` from PH6-T09) returns `Task<TicketDetailDto>` where the returned DTO contains the updated ticket with a refreshed UpdatedAt timestamp. The method throws exceptions on failure conditions:
- `KeyNotFoundException` when the ticket does not exist (PH6-T09 Step 2)
- `InvalidOperationException` when the requested status is not in the configured valid statuses list (PH6-T09 Step 3)
- `InvalidOperationException` when the transition from current status to new status is not allowed by configuration rules (PH6-T09 Step 4)

The try/catch block catches these exceptions and converts them to structured error objects rather than propagating unhandled exceptions through the MCP protocol. This is required because MCP tools must not throw exceptions that cannot be cleanly serialized through JSON-RPC. The success case returns a `TicketDetailDto` with all ticket fields including steps, dependencies, and refreshed audit timestamps.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify Service Layer Integration for ChangeStatus

- Step 2. Confirm that `ITicketService.ChangeStatusAsync(int id, string newStatus)` is defined in the service interface and returns a `Task<TicketDetailDto>`. Check the service interface file `SimpleTicketSystem.Api/Services/ITicketService.cs` to verify the method signature matches what `ChangeStatus` expects. The service layer handles all business logic including:
  - Ticket existence verification (throws `KeyNotFoundException` if not found) — PH6-T09 Step 2
  - Validation that new status is a configured valid value from `TicketWorkflowConfig.ValidStatuses` — PH6-T09 Step 3
  - Transition rule validation against `TicketWorkflowConfig.Transitions` — PH6-T09 Step 4
  - Throwing `InvalidOperationException` with descriptive message listing valid transitions when the transition is not allowed — PH6-T09 Step 4
  - Updating ticket.Status and ticket.UpdatedAt, then calling SaveChangesAsync on success — PH6-T09 Step 5

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 3. Build the Api project to confirm that the corrected `ChangeStatus` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `ChangeStatus` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, the service interface (`ITicketService`) from Phase 6, DTOs (`TicketDetailDto`, `StepDetailDto`) defined in Phase 3, and exception types (`KeyNotFoundException`, `InvalidOperationException`) from the .NET BCL.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Runtime Verification via MCP Endpoint

- Step 4. Start the API application using Aspire AppHost to test the `ChangeStatus` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools (configured in PH7-T09).

- Relevant Skills: aspire-getting-started-project-setup

- Step 5. Test the `ChangeStatus` tool by sending an MCP JSON-RPC request to change a ticket's status. First create or identify a test ticket, then invoke ChangeStatus to transition its status:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc":"2.0",
    "id":1,
    "method":"tools/call",
    "params":{
      "name":"ChangeStatus",
      "arguments":{
        "ticketId":1,
        "newStatus":"InProgress"
      }
    }
  }'
```

Replace `<port>` with the actual API port from launch settings. The response should contain a `TicketDetailDto`-structured object with the updated status and refreshed UpdatedAt timestamp for a valid transition. Test multiple scenarios: (a) successful valid transition (e.g., Draft → Ready, Ready → InProgress) returns full ticket data with updated status, (b) attempting to change status of a non-existent ticket ID returns a structured error with `KeyNotFoundException` message, (c) requesting an invalid status value not in the configured valid statuses list returns a structured error listing all valid statuses from `InvalidOperationException`, (d) requesting a disallowed transition (e.g., Completed → Draft) returns a structured error explaining that no further transitions are allowed from the current state.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the corrected `ChangeStatus` method that properly handles `Task<TicketDetailDto>` return type and catches `KeyNotFoundException` and `InvalidOperationException` exceptions.
- Verification Step 2. Verify that `ChangeStatus` returns structured error objects `{ error: true, message: "..." }` for all failure conditions (not found, invalid status, invalid transition) and a full `TicketDetailDto` on successful status change.
- Verification Step 3. Confirm that the method does not check `result == null` — this was an incorrect assumption from the PH8-T04 skeleton that did not match the actual service return type (`Task<TicketDetailDto>` which is non-nullable).
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `ChangeStatus` tool through the `/mcp` endpoint, verifying: (a) valid status transitions return updated ticket data with refreshed UpdatedAt timestamp, (b) non-existent ticket ID returns a "not found" error, (c) invalid status value returns an error listing all configured valid statuses, (d) disallowed transition returns an error explaining the violation and listing valid target statuses from the current state.

## Depends On
PH8-T08 (Implement DeleteTicket MCP Tool — establishes the exception handling pattern for catching service-layer exceptions and returning structured error objects), PH6-T09 (Implement ChangeStatusAsync with Config-Driven Validation — provides the underlying service method that `ChangeStatus` delegates to)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with parameter handling and error management best practices
- Consideration: The `ChangeStatus` tool must handle two distinct exception types from the service layer. `KeyNotFoundException` indicates a 404-style "not found" condition, while `InvalidOperationException` covers two business rule violations: (1) invalid status value not in configured valid statuses, and (2) disallowed transition between states. Both are caught and converted to structured MCP error objects rather than propagating exceptions through JSON-RPC.
- Consideration: The PH8-T04 skeleton for ChangeStatus assumed the service returned a nullable `TicketDetailDto?` and checked `result == null`. However, the actual service interface (`ITicketService.ChangeStatusAsync`) returns non-nullable `Task<TicketDetailDto>` — throwing exceptions on failure instead. This ticket corrects that mismatch by using try/catch exception handling instead of checking for null results.
- Evaluation: The ChangeStatus tool uses a flat error response structure `{ error: true, message: "..." }` rather than differentiating between error types (not found vs invalid status vs disallowed transition). This is intentional — the MCP protocol does not define HTTP status codes, so the error message content carries the semantic distinction. AI agents can parse the message to determine the failure reason and take appropriate action.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite, ITicketService Integration, Config-Driven Status Workflow
