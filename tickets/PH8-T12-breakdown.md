# Register MCP Server in Program.cs with Route Isolation

## Ticket ID
PH8-T12

## Ticket Title
Register the MCP Server in `Program.cs` Using `MapMcpServer()` with Explicit Route Metadata for `/mcp` Endpoint Isolation

## Description & Scope

Add MCP server registration and endpoint mapping to [`Program.cs`](SimpleTicketSystem.Api/Program.cs) so that the six ticket management tools defined in PH8-T04 through PH8-T10 are exposed via streamable HTTP transport at the `/mcp` endpoint. The MCP middleware must be registered with explicit route metadata (`WithMetadata(new RouteNameMetadata("MCP"))`) to isolate the `/mcp` endpoint from standard REST API routes, preventing routing conflicts between the MCP streamable HTTP transport and MVC/WebAPI endpoints.

This is the integration point that activates the entire Phase 8 (MCP Server Integration) work: it wires together the MCP SDK package (PH8-T01), the abstraction layer (PH8-T02/PH8-T03), the tool class with six methods (PH8-T04 through PH8-T10), and the JSON Schema definitions (PH8-T11) into a live, callable endpoint.

**In Scope:**
- Add `using` directives for MCP SDK types to [`Program.cs`](SimpleTicketSystem.Api/Program.cs)
- Register the MCP server in the DI container using `AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` during service configuration
- Map the MCP endpoint at `/mcp` with explicit route metadata (`WithMetadata(new RouteNameMetadata("MCP"))`) for routing isolation
- Verify that CORS is enabled (configured in PH7-T09) so browser-based MCP clients can reach the endpoint
- Test end-to-end: confirm the `/mcp` endpoint responds to JSON-RPC requests and does not interfere with existing REST API routes

**Out of Scope:**
- Creating or modifying MCP tool classes — those are defined in PH8-T04 through PH8-T10
- Defining JSON Schema for tool parameters (PH8-T11)
- Mapping MCP errors to ProblemDetails format (PH8-T13)
- Adding new REST API endpoints

## Implementation Steps

### Phase 1: Add MCP SDK Using Directives to Program.cs

- Step 1. Add the required `using` directives at the top of [`SimpleTicketSystem.Api/Program.cs`](SimpleTicketSystem.Api/Program.cs) for MCP SDK types and ASP.NET Core routing metadata. These imports enable access to `AddMcpServer()`, `MapMcp()` / `MapMcpServer()`, and `RouteNameMetadata`:

```csharp
using ModelContextProtocol.AspNetCore;
using Microsoft.AspNetCore.Routing;
```

The `ModelContextProtocol.AspNetCore` namespace provides the extension methods for MCP server registration (`AddMcpServer`) and endpoint mapping (`MapMcp`). The `Microsoft.AspNetCore.Routing` namespace provides `RouteNameMetadata` used for explicit route isolation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Register MCP Server in DI Container

- Step 2. In the service configuration section of [`SimpleTicketSystem.Api/Program.cs`](SimpleTicketSystem.Api/Program.cs), add MCP server registration after `AddOpenApi()` and before `t_Builder.Build()`. Use the builder pattern to configure HTTP transport and automatic tool discovery from the assembly:

```csharp
// Register MCP Server with streamable HTTP transport and auto-discover tools from this assembly
t_Builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
```

This registers `IMcpServer` in DI, configures the streamable HTTP transport for JSON-RPC communication, and scans the current assembly for classes marked with `[McpServerToolType]`. The `TicketMcpTool` class from PH8-T04 will be automatically discovered and its six tool methods registered.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Map MCP Endpoint with Route Isolation Metadata

- Step 3. In the HTTP request pipeline section of [`SimpleTicketSystem.Api/Program.cs`](SimpleTicketSystem.Api/Program.cs), add `MapMcp("/mcp")` with explicit route metadata for isolation. Place this after `UseHttpsRedirection()` and before `t_App.Run()`:

```csharp
// Map MCP endpoint at /mcp with explicit route name for isolation from REST API routes
t_App.MapMcp("/mcp").WithMetadata(new RouteNameMetadata("MCP"));
```

The `WithMetadata(new RouteNameMetadata("MCP"))` call assigns a unique route name to the MCP endpoint. This ensures that the `/mcp` streamable HTTP transport endpoint is clearly distinguished from MVC/WebAPI routes in the routing table, preventing conflicts where requests to `/mcp` might be incorrectly matched by catch-all REST API patterns or OpenAPI documentation generation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Verify CORS Configuration for MCP Endpoint Accessibility

- Step 4. Check that CORS is already configured in [`Program.cs`](SimpleTicketSystem.Api/Program.cs) from PH7-T09. The MCP endpoint requires CORS to be enabled so that browser-based MCP clients (e.g., MCP Inspector, browser developer tools) can make cross-origin requests to the `/mcp` endpoint. Verify that `app.UseCors()` is present in the middleware pipeline before `MapMcp("/mcp")`.

If CORS was not yet configured by PH7-T09, add it in the service configuration section:

```csharp
t_Builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
```

And ensure `UseCors()` is called in the middleware pipeline before mapping endpoints:

```csharp
t_App.UseCors();
```

- Relevant Skills: troubleshooting-aspnetcore, csharp-code-style

### Phase 5: Build and Verify Compilation

- Step 5. Build the API project to confirm that MCP server registration compiles correctly with all dependencies resolved:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `AddMcpServer()` method depends on the `ModelContextProtocol.AspNetCore` package added in PH8-T01. The `WithToolsFromAssembly()` call will scan for `[McpServerToolType]` classes — this should find `TicketMcpTool` from PH8-T04. The `RouteNameMetadata` type is part of the ASP.NET Core shared framework and does not require an additional package reference.

- Relevant Skills: csharp-code-style, troubleshooting-aspnetcore

### Phase 6: Runtime Verification — MCP Endpoint Accessibility

- Step 6. Start the application via Aspire AppHost and verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then check the console output or structured logs for MCP server initialization messages confirming that tools were discovered and registered.

- Relevant Skills: aspire-getting-started-project-setup

### Phase 7: Runtime Verification — Tool Discovery via JSON-RPC

- Step 7. Send a JSON-RPC `tools/list` request to the `/mcp` endpoint to verify that all six MCP tools are registered and discoverable. Use `curl` to call the MCP endpoint:

```bash
curl -X POST http://localhost:<API_PORT>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
```

Verify that the response contains all six tools: `read_ticket`, `create_ticket`, `update_ticket`, `delete_ticket`, `change_ticket_status`, and `search_for_ticket`. Each tool should include its name, description (from `[Description]` attributes), and parameter schema.

- Relevant Skills: aspire-getting-started-project-setup

### Phase 8: Runtime Verification — Route Isolation Confirmation

- Step 8. Verify that the `/mcp` endpoint does not interfere with existing REST API routes by confirming that standard API endpoints still function correctly alongside the MCP server. Test a known REST API endpoint (e.g., `GET /api/tickets`) to confirm it returns normal JSON responses and is not intercepted by the MCP middleware:

```bash
curl http://localhost:<API_PORT>/api/tickets
```

The response should be a standard JSON array of tickets, not an MCP JSON-RPC error. This confirms that route isolation is working correctly — the `/mcp` endpoint handles only requests to its specific path, while all other routes flow through the normal middleware pipeline.

- Relevant Skills: troubleshooting-aspnetcore

## Verification

- Verification Step 1. Confirm that [`SimpleTicketSystem.Api/Program.cs`](SimpleTicketSystem.Api/Program.cs) contains `using ModelContextProtocol.AspNetCore;` and `using Microsoft.AspNetCore.Routing;` at the top of the file.
- Verification Step 2. Verify that `AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` is present in the service configuration section, before `Build()`.
- Verification Step 3. Verify that `MapMcp("/mcp").WithMetadata(new RouteNameMetadata("MCP"))` is present in the middleware pipeline, after `UseHttpsRedirection()` and before `Run()`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and send a JSON-RPC `tools/list` request to `/mcp` — verify all six tools are returned with correct names, descriptions, and parameter schemas.
- Verification Step 6. Confirm route isolation by calling a REST API endpoint (e.g., `GET /api/tickets`) and verifying it returns normal JSON data, not an MCP error response.

## Depends On
PH8-T11 (Define JSON Schema for MCP Tool Parameters — completes all tool definitions including schemas; PH8-T12 registers the server that exposes these tools), PH7-T09 (Configure CORS in Program.cs — ensures browser-based MCP clients can reach the `/mcp` endpoint)

## References
- [Get started with .NET AI and the Model Context Protocol](https://learn.microsoft.com/dotnet/ai/get-started-mcp#develop-with-the-mcp-c-sdk) - Official Microsoft documentation on MCP C# SDK, including `AddMcpServer()`, `WithHttpTransport()`, and `MapMcp()` usage patterns
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Complete tutorial showing MCP server registration, tool discovery with `[McpServerToolType]`, and endpoint mapping at `/mcp`
- [Tutorial: Deploy a .NET MCP Server to Azure Container Apps](https://learn.microsoft.com/azure/container-apps/tutorial-mcp-server-dotnet) - Demonstrates the full flow from `AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` to `MapMcp("/mcp")` with CORS configuration
- [RouteNameMetadata Class](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.routing.routenamemetadata?view=aspnetcore-10.0) - API reference for the routing metadata class used to assign a unique route name for endpoint isolation
- Consideration: The MCP server is registered using `WithToolsFromAssembly()` which scans the current assembly (SimpleTicketSystem.Api) for `[McpServerToolType]` classes. This means any future tool types added to the Api project will be automatically discovered without modifying Program.cs — only the new class needs to be created and decorated with the attribute.
- Consideration: Route isolation using `RouteNameMetadata("MCP")` is a defensive measure. The `/mcp` path does not overlap with existing REST API routes (`/api/tickets/*`) since they use different prefixes. However, explicit route naming prevents issues if future endpoints are added that might share path segments or catch-all patterns.
- Evaluation: Using `MapMcp("/mcp")` rather than a custom middleware approach leverages the built-in MCP SDK integration with ASP.NET Core's endpoint routing system. This provides automatic JSON-RPC handling, streamable HTTP transport support, and tool discovery — reducing boilerplate compared to implementing these capabilities manually through the abstraction layer alone.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, RouteNameMetadata, Endpoint Routing, Dependency Injection, CORS, JSON-RPC
