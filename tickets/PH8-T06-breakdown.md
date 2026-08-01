# Implement CreateTicket MCP Tool

## Ticket ID
PH8-T06

## Ticket Title
Complete the `CreateTicket` MCP Tool Method with JSON Parameter Mapping to `CreateTicketRequestDto` and Service Layer Delegation

## Description & Scope

Complete the implementation of the `CreateTicket` MCP tool method within the existing `TicketMcpTool` class created in PH8-T04. The skeleton method was defined in PH8-T04 with a TODO comment for step array mapping. This ticket resolves that TODO by implementing proper JSON deserialization of MCP tool parameters into `StepInputDto` collections, constructing a complete `CreateTicketRequestDto`, and delegating to `ITicketService.CreateAsync`.

The CreateTicket tool is the primary creation path for AI agents interacting with the system via MCP. It must accept structured parameters (name, description, status, implementation steps, validation steps, dependencies), map them correctly to the existing DTO types used by the REST API, and return the created ticket as a `TicketDetailDto`-structured response through the MCP protocol.

**In Scope:**
- Implement JSON deserialization of step arrays (`object?` parameters) from MCP tool calls into `List<StepInputDto>` collections in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs`
- Complete the `CreateTicket` method body by constructing a full `CreateTicketRequestDto` and calling `_ticketService.CreateAsync()`
- Ensure error handling returns structured error objects (not exceptions) compatible with MCP protocol
- Verify DTO mapping from service return value to `TicketDetailDto` is correct
- Test end-to-end by invoking the CreateTicket tool through the `/mcp` endpoint

**Out of Scope:**
- Implementing other MCP tools (UpdateTicket, DeleteTicket, ChangeStatus, SearchForTicket — covered in PH8-T07 through PH8-T10)
- JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Implement Step Array JSON Deserialization Helper

- Step 1. Add a private helper method in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` that deserializes the `object?` MCP parameters into typed `List<StepInputDto>` collections. The MCP SDK passes complex array parameters as generic `object?` types, which must be serialized to JSON and then deserialized back into strongly-typed DTOs:

```csharp
private static List<StepInputDto>? DeserializeSteps(object? steps)
{
    if (steps == null)
    {
        return null;
    }

    var json = System.Text.Json.JsonSerializer.Serialize(steps);
    return System.Text.Json.JsonSerializer.Deserialize<List<StepInputDto>>(json);
}
```

This helper uses `System.Text.Json` to round-trip the generic object through JSON serialization and back into a typed collection. This approach is necessary because the MCP SDK passes parameters as loosely-typed objects, and direct casting does not work for complex nested structures. The method returns `null` when steps are not provided, matching the nullable design of `CreateTicketRequestDto.ImplementationSteps`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Complete CreateTicket Method Body

- Step 2. Replace the TODO stub in the `CreateTicket` method in `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` with a complete implementation that constructs `CreateTicketRequestDto` from MCP parameters and delegates to the service layer:

```csharp
/// <summary>
/// Creates a new ticket with specified details including steps and dependencies.
/// </summary>
[McpServerTool]
[Description("Create a new ticket with specified details")]
public async Task<object?> CreateTicket(
    [Description("Short title/name of the ticket (required)")] string name,
    [Description("Detailed description of the ticket (optional)")] string? description = null,
    [Description("Initial status (optional, defaults to configured default)")] string? status = null,
    [Description("Implementation steps as JSON array of {content, requiredSkills} (optional)")] 
        object? implementationSteps = null,
    [Description("Validation steps as JSON array of {content, requiredSkills} (optional)")] 
        object? validationSteps = null,
    [Description("Array of ticket IDs this ticket depends on (optional)")] 
        List<int>? dependsOnIds = null)
{
    var requestDto = new CreateTicketRequestDto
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
        var ticket = await _ticketService.CreateAsync(requestDto);
        return MapToTicketDetailDto(ticket);
    }
    catch (InvalidOperationException ex)
    {
        return new { error = true, message = ex.Message };
    }
}
```

The method constructs a complete `CreateTicketRequestDto` by mapping all MCP parameters including the deserialized step collections. The `try/catch` block catches validation errors from the service layer (e.g., empty Name, invalid step content) and returns them as structured error objects rather than throwing exceptions — this is required because MCP tools must not throw exceptions that cannot be cleanly serialized through JSON-RPC.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Verify Service Layer Integration

- Step 3. Confirm that `ITicketService.CreateAsync(CreateTicketRequestDto)` is defined in the service interface and returns a `TicketDetailDto`. Check the service interface file to verify the method signature matches what `CreateTicket` expects. The service layer handles all business logic including input validation, status defaulting from configuration, step creation with audit timestamps, dependency validation (PH6-T04), and circular dependency detection (PH6-T05).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build Verification

- Step 4. Build the Api project to confirm that the completed `CreateTicket` method compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The `CreateTicket` method depends on types from the MCP SDK (`[McpServerTool]`, `[Description]`) added in PH8-T01, domain models (`Ticket`, `Step`, `TicketDependency`) defined in Phase 3, DTOs (`CreateTicketRequestDto`, `StepInputDto`, `TicketDetailDto`, `StepDetailDto`) also defined earlier, and the service interface (`ITicketService`) from Phase 6.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 5: Runtime Verification via MCP Endpoint

- Step 5. Start the API application using Aspire AppHost to test the `CreateTicket` tool end-to-end through the MCP streamable HTTP transport:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Wait for the API to start successfully, then verify that the `/mcp` endpoint is accessible. The MCP server uses streamable HTTP transport as defined in the system design specification. CORS must be enabled for browser-based testing tools.

- Relevant Skills: aspire-getting-started-project-setup

- Step 6. Test the `CreateTicket` tool by sending an MCP JSON-RPC request to create a ticket with steps and dependencies. Use `curl` or a browser-based MCP client to call the `/mcp` endpoint:

```bash
curl -X POST http://localhost:<port>/mcp \
  -H "Content-Type: application/json" \
  -d '{
    "jsonrpc":"2.0",
    "id":1,
    "method":"tools/call",
    "params":{
      "name":"CreateTicket",
      "arguments":{
        "name":"Test Ticket via MCP",
        "description":"Created through the MCP CreateTicket tool",
        "implementationSteps":[{"content":"Step 1 content","requiredSkills":["C#"]}],
        "validationSteps":[{"content":"Verify step works"}],
        "dependsOnIds":[1]
      }
    }
  }'
```

Replace `<port>` with the actual API port from launch settings. The response should contain a `TicketDetailDto`-structured object with all ticket fields populated including assigned Id, CreatedAt, UpdatedAt, and step details. Test multiple scenarios: (a) minimal creation with only Name, (b) full creation with steps and dependencies, (c) invalid input that triggers service-layer validation errors (e.g., empty Name).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` contains the `DeserializeSteps` helper method and the completed `CreateTicket` method with no TODO comments remaining.
- Verification Step 2. Verify that `CreateTicket` constructs a complete `CreateTicketRequestDto` including deserialized step collections, not just primitive fields.
- Verification Step 3. Confirm that service-layer validation errors (e.g., `InvalidOperationException`) are caught and returned as structured error objects `{ error: true, message: "..." }`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and invoke the `CreateTicket` tool through the `/mcp` endpoint, verifying: (a) minimal ticket creation with only Name succeeds, (b) full creation with steps and dependencies returns complete TicketDetailDto data, (c) invalid input returns a structured error object.

## Depends On
PH8-T05 (Implement ReadTicket MCP Tool — verifies the `MapToTicketDetailDto` helper method exists and works correctly; PH8-T06 depends on this mapping infrastructure), PH6-T13 (Register TicketService in DI Container — ensures ITicketService is available for injection)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerTool]` method patterns with parameter handling and error management best practices
- [System.Text.Json JsonSerializer](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializer) - API reference for JSON serialization used in the `DeserializeSteps` helper method
- Consideration: The MCP SDK passes complex array parameters as generic `object?` types. Direct casting to `List<T>` does not work because the runtime type is a deserialized anonymous object or dictionary. Round-tripping through JSON serialization (`Serialize` then `Deserialize<List<StepInputDto>>`) is the most reliable approach for converting loosely-typed MCP parameters into strongly-typed DTOs.
- Consideration: Error handling in MCP tools must avoid throwing exceptions. The service layer throws `InvalidOperationException` for validation failures (e.g., empty Name, invalid step content). The MCP tool catches these and converts them to structured error objects compatible with the MCP protocol. This pattern will be formalized into ProblemDetails mapping in PH8-T13.
- Evaluation: Using `System.Text.Json` for parameter deserialization avoids adding a third-party JSON library dependency. Since .NET 10 includes mature System.Text.Json support, this is sufficient for the round-trip serialization needed by MCP tool parameters without introducing external dependencies.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, Entity Framework Core, SQLite, System.Text.Json
