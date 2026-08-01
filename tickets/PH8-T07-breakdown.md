# Implement UpdateTicket MCP Tool

## Ticket ID
PH8-T07

## Ticket Title
Complete the `UpdateTicket` MCP Tool Method with Partial Update Semantics and Step Array JSON Deserialization

## Description & Scope

Complete the implementation of the `UpdateTicket` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. The skeleton method was defined in PH8-T04 with a TODO comment for step array mapping. This ticket resolves that TODO by implementing proper JSON deserialization of MCP tool parameters into `List<StepInputDto>` collections, constructing a complete `UpdateTicketRequestDto`, and delegating to `ITicketService.UpdateAsync`.

The UpdateTicket tool provides the primary partial update path for AI agents interacting with the system via MCP. It must accept structured parameters (ticketId, name, description, status, implementation steps, validation steps, dependencies), map them correctly to the existing DTO types used by the REST API, and return the updated ticket as a `TicketDetailDto`-structured response through the MCP protocol. Partial update semantics mean that omitted fields retain their existing values — only explicitly provided parameters are modified.

**In Scope:**
- Complete the `UpdateTicket` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` by using the existing `DeserializeSteps` helper (from PH8-T06) to deserialize step array MCP parameters into `List<StepInputDto>` collections
- Construct a complete `UpdateTicketRequestDto` from all MCP parameters and call `_ticketService.UpdateAsync(ticketId, requestDto)`
- Ensure error handling returns structured error objects (not exceptions) compatible with MCP protocol for both "ticket not found" and service-layer validation errors
- Verify DTO mapping from service return value to `TicketDetailDto` is correct
- Test end-to-end by invoking the UpdateTicket tool through the `/mcp` endpoint

**Out of Scope:**
- Implementing other MCP tools (ReadTicket, CreateTicket, DeleteTicket, ChangeStatus, SearchForTicket — covered in PH8-T05, PH8-T06, PH8-T08, PH8-T09, PH8-T10)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Complete UpdateTicket Method Body Using Existing DeserializeSteps Helper

- Step 1. Replace the TODO stub in the `UpdateTicket` method in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` with a complete implementation that constructs `UpdateTicketRequestDto` from MCP parameters and delegates to the service layer. The `DeserializeSteps` helper method already exists from PH8-T06, so reuse it directly:

```csharp
/// <summary>
/// Updates an existing ticket's properties with partial update semantics.
/// </summary>
[McpServerTool]
[Description("Update an existing ticket's properties (partial update)")]
public async Task<object?> UpdateTicket(
    [Description("The ID of the ticket to update")] int ticketId,
    [Description("New name for the ticket (optional)")] string? name = null,
    [Description("New description (optional)")] string? description = null,
    [Description("New status (optional)")] string? status = null,
    [Description("Implementation steps to replace (optional)")] object? implementationSteps = null,
    [Description("Validation steps to replace (optional)")] object? validationSteps = null,
    [Description("Dependencies to set (optional, replaces existing)")] List<int>? dependsOnIds = null)
{
    var requestDto = new UpdateTicketRequestDto
    {
        Name = name,
        Description = description,
        Status = status,
        ImplementationSteps = DeserializeSteps(implementationSteps),
        ValidationSteps = DeserializeSteps(validationSteps),
        DependsOnIds = dependsOnIds
    };

    try
    {
        var ticket = await _ticketService.UpdateAsync(ticketId, requestDto);

        if (ticket == null)
        {
            return new { error = true, message = $"Ticket with ID {ticketId} not found" };
        }

        return MapToTicketDetailDto(ticket);
    }
    catch (InvalidOperationException ex)
    {
        return new { error = true, message = ex.Message };
    }
}
```

The method constructs a complete `UpdateTicketRequestDto` by mapping all MCP parameters including the deserialized step collections using the existing `DeserializeSteps` helper. Partial update semantics are enforced: null values in the DTO indicate "do not change", so only explicitly provided parameters overwrite existing data. The `try/catch` block catches validation errors from the service layer (e.g., invalid status, empty step content, circular dependency detection) and returns them as structured error objects rather than throwing exceptions — this is required because MCP tools must not throw exceptions that cannot be cleanly serialized through JSON-RPC.

When the ticket is not found (`UpdateAsync` returns null), a structured "not found" error object is returned instead of propagating an exception.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify Service Layer Integration for UpdateTicket

- Step 2. Confirm that `ITicketService.UpdateAsync(int id, UpdateTicketRequestDto request)` is defined in the service interface and returns a `TicketDetailDto?` (nullable). Check the service interface file to verify the method signature matches what `UpdateTicket` expects. The service layer handles all business logic including partial field application (PH6-T06), step collection replacement, dependency validation with circular detection (PH6-T07), status validation against configured valid statuses, and audit timestamp refresh.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 3. Build the Api project to confirm that the completed `UpdateTicket` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `UpdateTicket` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, domain models (`Ticket`, `Step`, `TicketDependency`) defined in Phase 3, DTOs (`UpdateTicketRequestDto`, `StepInputDto`, `TicketDetailDto`, `StepDetailDto`) also defined earlier, the helper method `DeserializeSteps` from PH8-T06, and the service interface (`ITicketService`) from Phase 6.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Runtime Verification via MCP Endpoint

- Step 4. Start the API application using Aspire AppHost to test the `UpdateTicket` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools.

- Relevant Skills: aspire-getting-started-project-setup

- Step 5. Test the `UpdateTicket` tool by sending an MCP JSON-RPC request to update a ticket with partial fields. First create a test ticket (via the API or CreateTicket MCP tool), then invoke UpdateTicket to modify only specific fields:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc":"2.0",
    "id":1,
    "method":"tools/call",
    "params":{
      "name":"UpdateTicket",
      "arguments":{
        "ticketId":1,
        "name":"Updated Ticket Name",
        "implementationSteps":[{"content":"New implementation step","requiredSkills":["C#"]}]
      }
    }
  }'
```

Replace `<port>` with the actual API port from launch settings. The response should contain a `TicketDetailDto`-structured object reflecting only the updated fields while preserving unchanged data (e.g., original description, validation steps, dependencies). Test multiple scenarios: (a) minimal update changing only Name, (b) full update modifying all fields including steps and dependencies, (c) invalid input that triggers service-layer validation errors (e.g., invalid status value), (d) non-existent ticket ID returning the "not found" error object.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the completed `UpdateTicket` method with no TODO comments remaining and uses the existing `DeserializeSteps` helper for step array deserialization.
- Verification Step 2. Verify that `UpdateTicket` constructs a complete `UpdateTicketRequestDto` including deserialized step collections, not just primitive fields, and delegates to `_ticketService.UpdateAsync(ticketId, requestDto)`.
- Verification Step 3. Confirm that service-layer validation errors (e.g., `InvalidOperationException`) are caught and returned as structured error objects `{ error: true, message: "..." }`, and that null ticket results also return a structured "not found" error object.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `UpdateTicket` tool through the `/mcp` endpoint, verifying: (a) partial update changes only specified fields while preserving others, (b) full update with steps and dependencies returns complete TicketDetailDto data, (c) invalid input returns a structured error object, (d) non-existent ticket ID returns a "not found" error.

## Depends On
PH8-T06 (Implement CreateTicket MCP Tool — provides the `DeserializeSteps` helper method that PH8-T07 reuses for step array deserialization; also establishes the error handling pattern), PH6-T13 (Register TicketService in DI Container — ensures ITicketService is available for injection)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with parameter handling and error management best practices
- Consideration: The `UpdateTicket` tool uses partial update semantics, meaning omitted parameters are not modified. This differs from the REST API convention where PUT typically replaces the full resource. However, this matches the design documented in SDS section 6.1 and the implementation of PH7-T06 (API endpoint) — both use partial update semantics on the PUT endpoint for flexibility.
- Consideration: The `DeserializeSteps` helper method is shared between CreateTicket (PH8-T06) and UpdateTicket (PH8-T07). Both tools receive step arrays as generic `object?` MCP parameters and need identical JSON round-trip deserialization. Reusing the same helper avoids code duplication and ensures consistent behavior across both operations.
- Evaluation: The UpdateTicket method catches `InvalidOperationException` from the service layer, which covers validation failures including invalid status values (PH6-T06), empty step content (PH6-T06), dependency referencing non-existent tickets (PH6-T07), and circular dependency detection (PH6-T07). A single catch block is sufficient because all these errors produce the same structured error response format in MCP.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite, System.Text.Json
