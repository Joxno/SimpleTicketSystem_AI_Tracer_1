# Implement McpAbstraction Class to Wrap MCP SDK Calls

## Ticket ID
PH8-T03

## Ticket Title
Implement the `McpAbstraction` Class That Wraps MCP SDK Calls Behind the `IMcpAbstraction` Interface

## Description & Scope

Create the concrete implementation class `McpAbstraction` that implements the `IMcpAbstraction` interface defined in PH8-T02. This class serves as the sole bridge between the SimpleTicketSystem.Api codebase and the pre-release `ModelContextProtocol.AspNetCore` SDK. All MCP tool registration, invocation, and discovery operations flow through this abstraction, ensuring that future SDK API changes require modifications only within this single class.

The `McpAbstraction` class must:
- **Register Tool Types:** Delegate to the MCP SDK to register a tool type (a class marked with `[McpServerToolType]`) with the MCP server framework
- **Invoke Tools:** Call a named tool by name with structured parameters, delegating to the MCP SDK's invocation mechanism and returning the result
- **Discover Registered Tools:** Return the list of registered tool names by querying the MCP SDK

**In Scope:**
- Create `McpAbstraction` class in `SimpleTicketSystem.Api/Mcp/` directory implementing `IMcpAbstraction`
- Implement all three interface methods: `RegisterToolType`, `InvokeToolAsync`, and `GetRegisteredToolNames`
- Use MCP SDK types internally (e.g., `IMcpServer`, tool registration APIs) while exposing only standard .NET types through the interface
- Register `McpAbstraction` as a service in DI readiness (prepare for PH8-T12 to wire it up)
- Add XML documentation comments to all public members

**Out of Scope:**
- Creating MCP tool classes (PH8-T04 through PH8-T10)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Defining JSON schemas for tool parameters (PH8-T11)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Create McpAbstraction Class Skeleton

- Step 1. Create the file `SimpleTicketSystem.Api/Mcp/McpAbstraction.cs` with the class skeleton implementing `IMcpAbstraction`. Add the required using directives for MCP SDK types at the top of the file:

```csharp
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol.Server;

namespace SimpleTicketSystem.Api.Mcp;
```

This establishes the foundation for the abstraction class. The `ModelContextProtocol.Server` namespace provides access to MCP SDK types like `IMcpServer`, tool registration APIs, and reflection utilities needed to discover `[McpServerTool]` decorated methods. The class will reside in the `SimpleTicketSystem.Api.Mcp` namespace alongside the interface it implements.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Define the `McpAbstraction` class with its constructor and private fields. The class needs to hold a reference to the MCP server instance for tool registration and invocation:

```csharp
/// <summary>
/// Concrete implementation of IMcpAbstraction that delegates to the ModelContextProtocol SDK.
/// Isolates the codebase from pre-release SDK API changes.
/// </summary>
public class McpAbstraction : IMcpAbstraction
{
    private readonly IMcpServer _mcpServer;
    private readonly HashSet<string> _registeredToolNames = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="McpAbstraction"/> class.
    /// </summary>
    /// <param name="mcpServer">The MCP server instance for tool registration and invocation.</param>
    public McpAbstraction(IMcpServer mcpServer)
    {
        _mcpServer = mcpServer;
    }
}
```

The `IMcpServer` is injected via DI (to be registered in PH8-T12). The `_registeredToolNames` hash set tracks tool names locally for fast discovery without querying the SDK each time. Using a `HashSet<string>` provides O(1) lookups and prevents duplicate registrations.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement RegisterToolType Method

- Step 3. Implement the `RegisterToolType` method that registers a tool type with the MCP server. This method must use reflection to discover methods decorated with `[McpServerTool]` and register them through the SDK:

```csharp
/// <inheritdoc />
public void RegisterToolType(Type toolType)
{
    var toolMethods = toolType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
        .Where(m => m.GetCustomAttribute<McpServerTool>() != null);

    foreach (var method in toolMethods)
    {
        var description = method.GetCustomAttribute<Description>()?.Description ?? method.Name;
        
        // Register the tool with the MCP server using SDK types
        _mcpServer.RegisterTool(new Tool(
            Name: method.Name,
            Description: description,
            InputSchema: BuildInputSchema(method)));

        _registeredToolNames.Add(method.Name);
    }
}
```

This method scans the provided type for methods marked with `[McpServerTool]`, extracts their descriptions from `[Description]` attributes, and registers each as an MCP tool. The `BuildInputSchema` helper (implemented in Step 4) converts method parameters into a JSON Schema object. Each registered tool name is tracked in `_registeredToolNames` for fast discovery.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Implement Input Schema Builder Helper

- Step 4. Add a private helper method `BuildInputSchema` that converts method parameters into a JSON Schema object compatible with the MCP protocol. This ensures tool parameters are properly typed for AI agent consumption:

```csharp
private static Microsoft.Extensions.AI.JsonSchema BuildInputSchema(MethodInfo method)
{
    var parameters = method.GetParameters();
    var properties = new System.Collections.Generic.Dictionary<string, Microsoft.Extensions.AI.JsonSchema>();

    foreach (var param in parameters)
    {
        var description = param.GetCustomAttribute<Description>()?.Description ?? param.Name;
        var jsonType = MapClrTypeToJsonSchema(param.ParameterType);
        
        properties[param.Name] = new Microsoft.Extensions.AI.JsonSchema
        {
            Type = jsonType,
            Description = description
        };
    }

    return new Microsoft.Extensions.AI.JsonSchema
    {
        Type = "object",
        Properties = properties
    };
}

private static string MapClrTypeToJsonSchema(Type clrType)
{
    return clrType.Name.ToLower() switch
    {
        "string" => "string",
        "int32" or "int" => "integer",
        "float" => "number",
        "double" => "number",
        "bool" or "boolean" => "boolean",
        _ => "string" // Default fallback for complex types
    };
}
```

This helper maps C# parameter types to JSON Schema types. The MCP protocol requires formal input schemas so AI agents can validate and construct tool calls correctly. Common types like `int`, `string`, `bool`, and `double` are mapped directly. Complex types default to `"string"` as a safe fallback, since most MCP tools in this system accept primitive parameters.

- Relevant Skills: csharp-code-style

### Phase 4: Implement InvokeToolAsync Method

- Step 5. Implement the `InvokeToolAsync` method that invokes a registered tool by name with the given parameters. This is the core delegation point where MCP SDK invocation happens:

```csharp
/// <inheritdoc />
public async Task<object?> InvokeToolAsync(
    string toolName,
    IEnumerable<McpToolParameter> parameters,
    CancellationToken cancellationToken = default)
{
    if (!_registeredToolNames.Contains(toolName))
    {
        throw new InvalidOperationException($"Tool '{toolName}' is not registered.");
    }

    var callArgs = parameters.ToDictionary(p => p.Name, p => p.Value);
    
    // Delegate to MCP SDK for tool invocation
    var result = await _mcpServer.InvokeToolAsync(toolName, callArgs, cancellationToken);
    
    return result;
}
```

This method first validates that the requested tool is registered (preventing calls to unknown tools). It then converts `McpToolParameter` objects into a dictionary for the SDK invocation. The MCP SDK handles parameter binding, type conversion, and method execution internally. The result is returned as `object?` matching the interface contract.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Implement GetRegisteredToolNames Method

- Step 6. Implement the `GetRegisteredToolNames` method that returns the collection of registered tool names:

```csharp
/// <inheritdoc />
public IReadOnlyCollection<string> GetRegisteredToolNames()
{
    return _registeredToolNames.AsReadOnly();
}
```

This simple delegation returns a read-only view of the internal hash set. No copying is needed since `AsReadOnly()` provides an immutable wrapper, preventing external modification of the tracked tool names.

- Relevant Skills: csharp-code-style

### Phase 6: Verify Build Succeeds with McpAbstraction Implementation

- Step 7. Build the Api project to confirm that the `McpAbstraction` class compiles correctly against both the interface and the MCP SDK package:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. At this stage, `McpAbstraction` is not yet registered in DI or used anywhere — it exists as a standalone implementation ready to be wired up by PH8-T12. Verify that the class properly implements all three methods from `IMcpAbstraction` and that no SDK types leak through the public interface.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/McpAbstraction.cs` exists and defines a class implementing `IMcpAbstraction` with all three methods: `RegisterToolType`, `InvokeToolAsync`, and `GetRegisteredToolNames`.
- Verification Step 2. Inspect the file to verify that MCP SDK types (e.g., `ModelContextProtocol.Server.*`) are used only internally within private members or implementation details, and do not appear in any public method signatures — confirming true interface isolation.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 4. Verify that the `McpAbstraction` constructor accepts `IMcpServer` via DI, confirming it is ready for dependency injection registration in PH8-T12.

## Depends On
PH8-T02 (Create IMcpAbstraction Interface — defines the contract that this class implements)

## References
- [Get started with .NET AI and the Model Context Protocol](https://learn.microsoft.com/dotnet/ai/get-started-mcp#develop-with-the-mcp-c-sdk) - Official Microsoft documentation on MCP SDK architecture, including server setup, tool registration, and invocation patterns
- [ModelContextProtocol.AspNetCore NuGet Package](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/) - NuGet page showing available versions, dependencies, and release notes for the ASP.NET Core MCP integration package
- [MCP C# SDK GitHub Repository](https://github.com/modelcontextprotocol/csharp-sdk) - Source repository for reviewing current API surface (e.g., `IMcpServer`, `Tool`, registration methods) that this abstraction wraps
- Consideration: The `BuildInputSchema` method maps C# types to JSON Schema. This is a simplified mapping that covers common primitive types. If future tools require complex object parameters (nested schemas, arrays, enums), this helper will need extension. For the current ticket system scope, all tool parameters are primitives, so this level of detail is sufficient.
- Consideration: The `McpAbstraction` class maintains its own `_registeredToolNames` hash set rather than querying the SDK for tool discovery. This avoids coupling to SDK internals and provides fast O(1) lookups. The trade-off is that tool registration must go through this class consistently — registering tools directly with the SDK would create an inconsistency.
- Evaluation: Using `IMcpServer` as the internal delegation target provides direct access to MCP SDK capabilities while keeping the public interface clean. An alternative approach would be to use reflection-based invocation without `IMcpServer`, but this would duplicate the SDK's tool management logic and lose integration with its lifecycle, error handling, and transport layer.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, Interface Abstraction Pattern, Dependency Injection, JSON Schema
