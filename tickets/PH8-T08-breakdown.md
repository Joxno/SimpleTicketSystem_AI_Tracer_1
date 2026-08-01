# Implement DeleteTicket MCP Tool

## Ticket ID
PH8-T08

## Ticket Title
Complete the `DeleteTicket` MCP Tool Method with Proper Error Handling, Service Return Type Alignment, and End-to-End Verification

## Description & Scope

Complete the implementation of the `DeleteTicket` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. The skeleton method was defined in PH8-T04 but contains a return type mismatch: it calls `_ticketService.DeleteAsync(ticketId)` and checks `result.Success`, yet the actual service interface (PH6-T08) returns `Task<bool>` — not a result wrapper object with `.Success` and `.ErrorMessage` properties.

This ticket resolves that mismatch by rewriting the method body to properly handle the boolean return value from the service layer, catch exceptions thrown by the service (`KeyNotFoundException` for non-existent tickets, `InvalidOperationException` for dependent ticket rejection), and return structured error objects compatible with the MCP protocol. The DeleteTicket tool provides the primary deletion path for AI agents interacting with the system via MCP.

**In Scope:**
- Fix the `DeleteTicket` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to align with the actual service return type (`Task<bool>`) from PH6-T08
- Add proper exception handling for `KeyNotFoundException` (ticket not found) and `InvalidOperationException` (dependent tickets exist), returning structured error objects
- Return a success object on successful deletion with the deleted ticket ID
- Verify end-to-end by invoking the DeleteTicket tool through the `/mcp` endpoint

**Out of Scope:**
- Implementing other MCP tools (ReadTicket, CreateTicket, UpdateTicket, ChangeStatus, SearchForTicket — covered in PH8-T04, PH8-T05, PH8-T06, PH8-T07, PH8-T09, PH8-T10)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Fix DeleteTicket Method Body to Align with Service Return Type

- Step 1. Replace the existing `DeleteTicket` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to correctly handle the `Task<bool>` return type from `_ticketService.DeleteAsync(ticketId)`. The current skeleton incorrectly assumes a result wrapper object with `.Success` and `.ErrorMessage` properties, but the service returns a plain boolean. Rewrite the method with proper try/catch error handling:

```csharp
/// <summary>
/// Deletes a ticket by ID. Fails if other tickets depend on this one.
/// </summary>
[McpServerTool]
[Description("Delete a ticket by ID")]
public async Task<object?> DeleteTicket(
    [Description("The ID of the ticket to delete")] int ticketId)
{
    try
    {
        var result = await _ticketService.DeleteAsync(ticketId);

        if (!result)
        {
            return new { error = true, message = $"Failed to delete ticket with ID {ticketId}" };
        }

        return new { success = true, message = $"Ticket {ticketId} deleted successfully" };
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

The service layer (`DeleteTicketAsync` from PH6-T08) returns `Task<bool>` where `true` indicates successful deletion. The method throws exceptions on failure conditions:
- `KeyNotFoundException` when the ticket does not exist (PH6-T08 Step 1)
- `InvalidOperationException` when other tickets depend on the target ticket (PH6-T08 Step 2)

The try/catch block catches these exceptions and converts them to structured error objects rather than propagating unhandled exceptions through the MCP protocol. This is required because MCP tools must not throw exceptions that cannot be cleanly serialized through JSON-RPC. The success case returns a simple object with `success` and `message` fields for clear AI agent parsing.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify Service Layer Integration for DeleteTicket

- Step 2. Confirm that `ITicketService.DeleteAsync(int ticketId)` is defined in the service interface and returns a `Task<bool>`. Check the service interface file `SimpleTicketSystem.Api/Services/ITicketService.cs` to verify the method signature matches what `DeleteTicket` expects. The service layer handles all business logic including:
  - Ticket existence verification (throws `KeyNotFoundException` if not found) — PH6-T08 Step 1
  - Reverse dependency lookup querying `TicketDependencies.Where(d => d.TargetTicketId == ticketId)` — PH6-T08 Step 2
  - Throwing `InvalidOperationException` with dependent ticket IDs listed when dependents exist — PH6-T08 Step 2
  - EF Core cascade delete of associated steps and dependency records on successful deletion — PH6-T08 Step 3

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 3. Build the Api project to confirm that the corrected `DeleteTicket` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `DeleteTicket` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, the service interface (`ITicketService`) from Phase 6, and exception types (`KeyNotFoundException`, `InvalidOperationException`) from the .NET BCL.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Runtime Verification via MCP Endpoint

- Step 4. Start the API application using Aspire AppHost to test the `DeleteTicket` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools (configured in PH7-T09).

- Relevant Skills: aspire-getting-started-project-setup

- Step 5. Test the `DeleteTicket` tool by sending an MCP JSON-RPC request to delete a ticket. First create a test ticket (via the API or CreateTicket MCP tool), then invoke DeleteTicket to remove it:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc":"2.0",
    "id":1,
    "method":"tools/call",
    "params":{
      "name":"DeleteTicket",
      "arguments":{
        "ticketId":1
      }
    }
  }'
```

Replace `<port>` with the actual API port from launch settings. The response should contain `{ success: true, message: "Ticket 1 deleted successfully" }` for a valid deletion. Test multiple scenarios: (a) successful deletion of an independent ticket returns the success object, (b) attempting to delete a non-existent ticket ID returns a structured error with `KeyNotFoundException` message, (c) attempting to delete a ticket that others depend on returns a structured error listing the dependent ticket IDs from `InvalidOperationException`, (d) verify cascade delete by checking that associated steps and dependency records are removed from the database.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the corrected `DeleteTicket` method that properly handles `Task<bool>` return type and catches `KeyNotFoundException` and `InvalidOperationException` exceptions.
- Verification Step 2. Verify that `DeleteTicket` returns structured error objects `{ error: true, message: "..." }` for all failure conditions (not found, dependents exist) and a success object `{ success: true, message: "..." }` on successful deletion.
- Verification Step 3. Confirm that the method does not reference `.Success` or `.ErrorMessage` properties — these were incorrect assumptions from the PH8-T04 skeleton that did not match the actual service return type.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `DeleteTicket` tool through the `/mcp` endpoint, verifying: (a) successful deletion returns a success object with the ticket ID, (b) non-existent ticket ID returns a "not found" error, (c) ticket with dependents returns an error listing dependent IDs, (d) cascade delete removes associated steps and dependency records from the database.

## Depends On
PH8-T07 (Implement UpdateTicket MCP Tool — establishes the error handling pattern for catching service-layer exceptions and returning structured error objects), PH6-T08 (Implement DeleteTicketAsync - Dependent Check — provides the underlying service method that `DeleteTicket` delegates to)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with parameter handling and error management best practices
- Consideration: The `DeleteTicket` tool must handle two distinct exception types from the service layer. `KeyNotFoundException` indicates a 404-style "not found" condition, while `InvalidOperationException` indicates a business rule violation (dependent tickets exist). Both are caught and converted to structured MCP error objects rather than propagating exceptions through JSON-RPC.
- Consideration: The PH8-T04 skeleton for DeleteTicket assumed the service returned a result wrapper object with `.Success` and `.ErrorMessage` properties. However, the actual service interface (`ITicketService.DeleteAsync`) returns `Task<bool>` — a simple boolean success indicator. This ticket corrects that mismatch by using try/catch exception handling instead of checking a result object property.
- Evaluation: The DeleteTicket tool uses a flat error response structure `{ error: true, message: "..." }` rather than differentiating between error types (not found vs dependents). This is intentional — the MCP protocol does not define HTTP status codes, so the error message content carries the semantic distinction. AI agents can parse the message to determine the failure reason.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite, ITicketService Integration
