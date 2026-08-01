# Implement ReadTicket MCP Tool

## Ticket ID
PH8-T05

## Ticket Title
Implement and Verify the `ReadTicket` MCP Tool Method in `TicketMcpTool`

## Description & Scope

Complete the implementation of the `ReadTicket` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. This tool accepts a `ticketId` parameter, calls `ITicketService.GetByIdAsync`, and returns full ticket data including steps and audit timestamps via the MCP protocol. The method skeleton was already defined in PH8-T04; this ticket ensures it is fully functional with proper error handling, DTO mapping, and end-to-end verification through the MCP transport layer.

**In Scope:**
- Verify the `ReadTicket` method in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` correctly calls `ITicketService.GetByIdAsync(ticketId)`
- Ensure null ticket handling returns a structured error object (not an exception) compatible with MCP protocol
- Confirm DTO mapping from `Ticket` domain model to `TicketDetailDto` is correct and complete
- Validate that the method signature matches MCP SDK requirements (`[McpServerTool]`, `[Description]`, parameter descriptions)
- Test the tool end-to-end by starting the API and invoking the MCP endpoint

**Out of Scope:**
- Implementing other MCP tools (CreateTicket, UpdateTicket, DeleteTicket, ChangeStatus, SearchForTicket — covered in PH8-T06 through PH8-T10)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Verify ReadTicket Method Implementation

- Step 1. Inspect `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` and confirm the `ReadTicket` method exists with the correct signature, attributes, and delegation to `ITicketService.GetByIdAsync`. The method should match this structure:

```csharp
/// <summary>
/// Reads full details of a specific ticket by ID, including all steps and audit timestamps.
/// </summary>
/// <param name="ticketId">The ID of the ticket to read.</param>
[McpServerTool]
[Description("Read full details of a specific ticket by ID")]
public async Task<object?> ReadTicket(
    [Description("The ID of the ticket to read")] int ticketId)
{
    var ticket = await _ticketService.GetByIdAsync(ticketId);
    
    if (ticket == null)
    {
        return new { error = true, message = $"Ticket with ID {ticketId} not found" };
    }

    return MapToTicketDetailDto(ticket);
}
```

The `[McpServerTool]` attribute marks this method as an invocable MCP tool. The `[Description]` attributes on the method and parameter help AI agents understand what the tool does and what input it expects. When a ticket is not found, the method returns a structured error object rather than throwing — this is important because MCP tools should return descriptive errors instead of exceptions, which maps cleanly to ProblemDetails format in PH8-T13.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Verify that the `MapToTicketDetailDto` helper method exists and correctly maps all properties from the `Ticket` domain model to `TicketDetailDto`. Inspect the mapping in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs`:

```csharp
private static TicketDetailDto MapToTicketDetailDto(Ticket ticket)
{
    return new TicketDetailDto
    {
        Id = ticket.Id,
        Status = ticket.Status,
        Name = ticket.Name,
        Description = ticket.Description,
        ImplementationSteps = ticket.ImplementationSteps.Select(s => new StepDetailDto
        {
            Id = s.Id,
            Content = s.Content,
            RequiredSkills = s.RequiredSkills
        }).ToList(),
        ValidationSteps = ticket.ValidationSteps.Select(s => new StepDetailDto
        {
            Id = s.Id,
            Content = s.Content,
            RequiredSkills = s.RequiredSkills
        }).ToList(),
        DependsOnIds = ticket.Dependencies?.Select(d => d.TargetTicketId).ToList() ?? new List<int>(),
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };
}
```

This mapping converts the `Ticket` entity (with nested `Step` collections and `TicketDependency` relationships) into a flat DTO structure suitable for serialization by the MCP protocol. The `DependsOnIds` field uses null-coalescing to handle tickets with no dependencies gracefully.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify ITicketService Integration

- Step 3. Confirm that `ITicketService.GetByIdAsync(int ticketId)` is defined in the service interface and returns a `Ticket?` (nullable). Check the service interface file to verify the method signature matches what `ReadTicket` expects. The service layer handles data access, EF Core queries, and relationship loading — the MCP tool should not duplicate any of this logic.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 4. Build the Api project to confirm that the `ReadTicket` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `ReadTicket` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, domain models (`Ticket`, `Step`, `TicketDependency`) defined in earlier phases, DTOs (`TicketDetailDto`, `StepDetailDto`) also defined earlier, and the service interface (`ITicketService`) from Phase 6.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Runtime Verification via MCP Endpoint

- Step 5. Start the API application using Aspire AppHost to test the `ReadTicket` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools.

- Relevant Skills: aspire-getting-started-project-setup

- Step 6. Test the `ReadTicket` tool by sending an MCP JSON-RPC request to invoke the tool with a valid ticket ID. Use a tool like `curl` or a browser-based MCP client to call the `/mcp` endpoint and verify that the response contains full ticket data including steps, dependencies, and audit timestamps:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"ReadTicket","arguments":{"ticketId":1}}}'
```

Replace `<port>` with the actual API port from launch settings. The response should contain a `TicketDetailDto`-structured object with all ticket fields populated. Test with both an existing ticket ID (should return data) and a non-existent ticket ID (should return the structured error object with `error: true`).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the `ReadTicket` method decorated with `[McpServerTool]` and `[Description]` attributes, accepting an `int ticketId` parameter with a `[Description]` attribute.
- Verification Step 2. Verify that `ReadTicket` delegates to `_ticketService.GetByIdAsync(ticketId)` — no data access or business logic is duplicated in the tool method.
- Verification Step 3. Confirm that when `GetByIdAsync` returns null, the method returns a structured error object `{ error: true, message: "..." }` and does not throw an exception.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `ReadTicket` tool through the `/mcp` endpoint, verifying that it returns complete ticket data (including steps, dependencies, and audit timestamps) for a valid ticket ID and a structured error for an invalid ticket ID.

## Depends On
PH8-T04 (Create TicketMcpTool Class with [McpServerToolType] — defines the `TicketMcpTool` class skeleton including the `ReadTicket` method stub that this ticket verifies and validates)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with error handling best practices
- [Tutorial: Deploy a .NET MCP server to Azure Container Apps](https://learn.microsoft.com/azure/container-apps/tutorial-mcp-server-dotnet) - Demonstrates the complete flow from tool definition to invocation via streamable HTTP transport
- Consideration: The `ReadTicket` method returns `Task<object?>` rather than a strongly-typed DTO directly. This is because the MCP SDK serializes return values through JSON-RPC, and returning `object?` allows flexible response shapes (success data or structured error objects) without requiring custom serialization attributes on every possible return type.
- Consideration: Error handling in MCP tools must avoid throwing exceptions. Exceptions are not cleanly serialized by the MCP protocol. Instead, return a structured object with an `error` field and descriptive message. This pattern will be formalized into ProblemDetails mapping in PH8-T13.
- Evaluation: The `ReadTicket` tool returns full ticket data including implementation steps, validation steps, dependencies, and audit timestamps. For search operations (PH8-T10), a lighter `SummaryTicketDto` is used to reduce payload size. This two-tier approach balances completeness for single-ticket reads with efficiency for bulk queries.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite
