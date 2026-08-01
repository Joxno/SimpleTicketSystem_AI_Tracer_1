# Implement SearchForTicket MCP Tool

## Ticket ID
PH8-T10

## Ticket Title
Implement and Verify the `SearchForTicket` MCP Tool Method in `TicketMcpTool`

## Description & Scope

Complete the implementation of the `SearchForTicket` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. This tool accepts a search query parameter, calls `ITicketService.SearchAsync(query)`, and returns an array of `SummaryTicketDto` objects (no step details) via the MCP protocol. The method skeleton was already defined in PH8-T04; this ticket ensures it is fully functional with proper error handling, DTO mapping, and end-to-end verification through the MCP transport layer.

This is the final tool implementation before moving to JSON Schema definitions (PH8-T11). Unlike `ReadTicket` which returns full ticket data including steps, `SearchForTicket` returns lightweight summary data optimized for bulk queries — matching the two-tier DTO approach described in SDS Section 6.1.

**In Scope:**
- Implement the `SearchForTicket` method in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to call `ITicketService.SearchAsync(query)` and return an array of summary ticket objects
- Ensure error handling for invalid search queries (null/whitespace) returns a structured error object compatible with MCP protocol
- Confirm DTO mapping from `SummaryTicketDto[]` returned by the service layer to MCP-compatible response format
- Validate that the method signature matches MCP SDK requirements (`[McpServerTool]`, `[Description]`, parameter descriptions)
- Test the tool end-to-end by starting the API and invoking the MCP endpoint with search queries

**Out of Scope:**
- Implementing other MCP tools (ReadTicket, CreateTicket, UpdateTicket, DeleteTicket, ChangeStatus — covered in PH8-T05 through PH8-T09)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Implement SearchForTicket Method Body

- Step 1. Replace the existing `SearchForTicket` method body in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` to correctly call `_ticketService.SearchAsync(query)` and return an array of summary ticket objects. The service layer (`SearchAsync` from PH6-T11) returns `Task<SummaryTicketDto[]>` where the returned array contains lightweight ticket summaries without step details. Implement with proper error handling:

```csharp
/// <summary>
/// Searches for tickets by keyword across Name and Description fields using case-insensitive substring matching.
/// Returns summary data only (no step details).
/// </summary>
[McpServerTool]
[Description("Search for tickets by keyword across name and description")]
public async Task<object?> SearchForTicket(
    [Description("Search keyword to match against ticket names and descriptions")] string query)
{
    try
    {
        var results = await _ticketService.SearchAsync(query);

        return results.Select(s => new
        {
            s.Id,
            s.Status,
            s.Name,
            s.Description,
            s.DependsOnIds
        }).ToArray();
    }
    catch (ArgumentException ex)
    {
        return new { error = true, message = ex.Message };
    }
}
```

The `[McpServerTool]` attribute marks this method as an invocable MCP tool. The `[Description]` attributes on the method and parameter help AI agents understand what the tool does and what input it expects. When a search query is invalid (null or whitespace), `SearchAsync` throws `ArgumentException` — PH6-T11 Step 1 validates the query at entry. This exception is caught and converted to a structured error object rather than propagating through JSON-RPC, following the same pattern established in PH8-T09 for ChangeStatus.

The success case returns an array of summary ticket objects with Id, Status, Name, Description (truncated), and DependsOnIds — matching the `SummaryTicketDto` shape from SDS Section 6.1. Using anonymous types (`new { ... }`) ensures clean JSON serialization through the MCP protocol without requiring additional DTO classes for the response payload.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify ITicketService.SearchAsync Integration

- Step 2. Confirm that `ITicketService.SearchAsync(string query)` is defined in the service interface and returns a `Task<SummaryTicketDto[]>`. Check the service interface file `SimpleTicketSystem.Api/Services/ITicketService.cs` to verify the method signature matches what `SearchForTicket` expects. The service layer handles all search logic including:
  - Input validation — throws `ArgumentException` if query is null or whitespace (PH6-T11 Step 1)
  - Case-insensitive substring matching across Name and Description fields using OR logic (PH6-T11 Step 2)
  - Loading ticket dependencies from the TicketDependencies junction table in a single batch query to avoid N+1 problems (PH6-T11 Step 3)
  - Truncating Description to 200 characters maximum per SDS Section 6.1 (PH6-T11 Step 4)
  - Resolving dependency IDs from the TicketDependencies junction table for each matching ticket (PH6-T11 Step 4)
  - Returning an empty array when no tickets match the search criteria

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 3. Build the Api project to confirm that the `SearchForTicket` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `SearchForTicket` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, DTOs (`SummaryTicketDto`) defined in Phase 3 (PH3-T05), and the service interface (`ITicketService.SearchAsync`) from Phase 6 (PH6-T11).

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Runtime Verification via MCP Endpoint

- Step 4. Start the API application using Aspire AppHost to test the `SearchForTicket` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools (configured in PH7-T09).

- Relevant Skills: aspire-getting-started-project-setup

- Step 5. Test the `SearchForTicket` tool by sending an MCP JSON-RPC request to search for tickets using a keyword. Use `curl` or a browser-based MCP client to call the `/mcp` endpoint and verify that the response contains an array of summary ticket objects:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"SearchForTicket","arguments":{"query":"test"}}}'
```

Replace `<port>` with the actual API port from launch settings. The response should contain an array of summary ticket objects (Id, Status, Name, Description, DependsOnIds) for each matching ticket. Test multiple scenarios: (a) search with a keyword that matches existing tickets returns correct results with truncated descriptions and dependency IDs, (b) search with a keyword that matches no tickets returns an empty array `[]`, (c) search with an empty or whitespace-only query returns a structured error object `{ error: true, message: "..." }` reflecting the `ArgumentException` from the service layer.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the `SearchForTicket` method decorated with `[McpServerTool]` and `[Description]` attributes, accepting a `string query` parameter with a `[Description]` attribute.
- Verification Step 2. Verify that `SearchForTicket` delegates to `_ticketService.SearchAsync(query)` — no data access or search logic is duplicated in the tool method.
- Verification Step 3. Confirm that when `SearchAsync` throws `ArgumentException` for invalid queries, the method returns a structured error object `{ error: true, message: "..." }` and does not propagate the exception through JSON-RPC.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `SearchForTicket` tool through the `/mcp` endpoint, verifying: (a) valid search keywords return an array of summary ticket objects with correct fields (Id, Status, Name, Description, DependsOnIds), (b) no matches returns an empty array, (c) invalid query (empty/whitespace) returns a structured error object.

## Depends On
PH8-T09 (Implement ChangeStatus MCP Tool — establishes the exception handling pattern for catching service-layer exceptions and returning structured error objects), PH6-T11 (Implement SearchAsync with Case-Insensitive Substring Match — provides the underlying service method that `SearchForTicket` delegates to)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with parameter handling and error management best practices
- Consideration: The `SearchForTicket` tool returns an array of summary objects rather than full ticket data. This is intentional — search operations can return many results, and including step details for each would create unnecessarily large payloads. The two-tier DTO approach (SummaryTicketDto for lists/searches, TicketDetailDto for single-ticket reads) balances efficiency with completeness as specified in SDS Section 6.1.
- Consideration: The method uses anonymous types (`new { ... }`) for the response payload rather than returning `SummaryTicketDto` objects directly. This avoids requiring the MCP SDK to serialize named DTO classes and produces cleaner JSON output through the streamable HTTP transport.
- Evaluation: The search tool catches `ArgumentException` from the service layer, which is thrown when the query parameter is null or whitespace. Unlike other tools that catch `KeyNotFoundException` (not found) or `InvalidOperationException` (business rule violation), SearchForTicket only needs to handle input validation errors since the search operation itself cannot fail — it always returns results (possibly an empty array).

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite, ITicketService Integration, SummaryTicketDto, Case-Insensitive Substring Search
