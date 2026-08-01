# Create IMcpAbstraction Interface for MCP SDK Isolation

## Ticket ID
PH8-T02

## Ticket Title
Define the `IMcpAbstraction` Interface to Isolate the Codebase from Pre-Release MCP SDK API Changes

## Description & Scope

Create an interface (`IMcpAbstraction`) that serves as an abstraction layer between the SimpleTicketSystem.Api codebase and the pre-release `ModelContextProtocol.AspNetCore` SDK. Since the MCP SDK is a pre-release package with an unstable API surface, this abstraction ensures that future SDK changes require modifications only in the implementation class (PH8-T03), not across all tool definitions, registration code, or invocation logic throughout the application.

This ticket focuses solely on defining the interface contract — no implementation is written here. The interface must define methods for:
- **Tool Registration:** Registering a tool type with the MCP server framework
- **Tool Invocation:** Calling a named tool with structured parameters and receiving results
- **Tool Discovery:** Retrieving the list of registered tools

**In Scope:**
- Create `IMcpAbstraction` interface in the Api project under a dedicated folder (e.g., `Mcp/`)
- Define all required method signatures for tool registration, invocation, and discovery
- Add XML documentation comments to every method and parameter
- Verify the interface compiles cleanly against existing dependencies

**Out of Scope:**
- Implementing the abstraction class (PH8-T03)
- Creating MCP tool classes (PH8-T04 through PH8-T10)
- Registering the MCP server in Program.cs (PH8-T12)
- Defining JSON schemas for tool parameters (PH8-T11)

## Implementation Steps

### Phase 1: Create Directory Structure for MCP Abstraction Layer

- Step 1. Create a new directory `Mcp` under the Api project to house all MCP-related code (interface, implementation, and tool classes). Run this command from the project root:

```bash
mkdir SimpleTicketSystem.Api/Mcp
```

This directory will contain `IMcpAbstraction.cs`, `McpAbstraction.cs`, and later the ticket-specific tool class. Keeping MCP code in a dedicated folder follows Clean Architecture separation of concerns and makes it easy to locate and modify MCP-related code when the SDK evolves.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define Core Types for Tool Invocation

Before defining the interface, create lightweight types that represent tool parameters and results in a way independent of the MCP SDK. These types will be used by both the abstraction interface and the concrete implementation.

- Step 2. Create the file `SimpleTicketSystem.Api/Mcp/McpToolParameter.cs` to define a simple key-value pair type for passing structured arguments to tools:

```csharp
namespace SimpleTicketSystem.Api.Mcp;

/// <summary>
/// Represents a single named parameter for an MCP tool invocation.
/// </summary>
public record McpToolParameter(string Name, object Value);
```

This record provides a clean, SDK-independent way to pass parameters to tools. Using `object` for the value type allows flexibility across different parameter types (string, int, bool, etc.) without coupling to MCP SDK-specific types like `JsonElement`. The `record` type provides value equality and immutability by default.

- Relevant Skills: csharp-code-style

### Phase 3: Define the IMcpAbstraction Interface

- Step 3. Create the file `SimpleTicketSystem.Api/Mcp/IMcpAbstraction.cs` with the complete interface definition. The interface must include the following methods:

```csharp
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleTicketSystem.Api.Mcp;

/// <summary>
/// Abstraction layer for MCP server operations, isolating the codebase from pre-release SDK API changes.
/// </summary>
public interface IMcpAbstraction
{
    /// <summary>
    /// Registers a tool type with the MCP server. The type must contain methods decorated with [McpServerTool].
    /// </summary>
    /// <param name="toolType">The type containing MCP tool methods to register.</param>
    void RegisterToolType(System.Type toolType);

    /// <summary>
    /// Invokes a registered MCP tool by name with the given parameters.
    /// </summary>
    /// <param name="toolName">The name of the tool to invoke.</param>
    /// <param name="parameters">Key-value pairs representing the tool's input arguments.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>The result of the tool invocation as a structured object.</returns>
    Task<object?> InvokeToolAsync(string toolName, IEnumerable<McpToolParameter> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the names of all currently registered tools.
    /// </summary>
    /// <returns>A collection of registered tool names.</returns>
    IReadOnlyCollection<string> GetRegisteredToolNames();
}
```

Place this file at `SimpleTicketSystem.Api/Mcp/IMcpAbstraction.cs`. The interface uses only standard .NET types (`Type`, `object?`, `IEnumerable<T>`, `IReadOnlyCollection<T>`) to avoid coupling to MCP SDK-specific types. XML documentation is included on every member for IntelliSense support and API clarity.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Using Directive to Program.cs (Optional Preparation)

- Step 4. No code changes are needed in `SimpleTicketSystem.Api/Program.cs` at this stage. The interface is not yet implemented or registered in DI. This step is documented for completeness — the interface file creation is sufficient for this ticket. Future tickets (PH8-T03 and PH8-T12) will handle implementation, registration, and DI wiring.

- Relevant Skills: csharp-code-style

### Phase 5: Verify Build Succeeds with New Interface

- Step 5. Build the Api project to confirm that the new interface and supporting types compile without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `Mcp` directory now contains two files (`IMcpAbstraction.cs` and `McpToolParameter.cs`) that are self-contained and do not depend on the MCP SDK package directly — they use only standard .NET types. This is intentional: the abstraction interface itself should be stable even if the underlying SDK changes dramatically.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/IMcpAbstraction.cs` exists and contains the `IMcpAbstraction` interface with three methods: `RegisterToolType`, `InvokeToolAsync`, and `GetRegisteredToolNames`.
- Verification Step 2. Confirm that `SimpleTicketSystem.Api/Mcp/McpToolParameter.cs` exists and defines a record type with `Name` (string) and `Value` (object) properties in the `SimpleTicketSystem.Api.Mcp` namespace.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 4. Inspect `IMcpAbstraction.cs` to verify that all method signatures use only standard .NET types (no references to `ModelContextProtocol.*` namespaces), confirming the interface is truly SDK-independent.

## Depends On
PH8-T01 (Add MCP SDK NuGet Package — establishes the SDK dependency so downstream tickets can reference it)

## References
- [MCP C# SDK GitHub Repository](https://github.com/modelcontextprotocol/csharp-sdk) - Source repository for the official MCP C# SDK; review to understand current API surface that this abstraction is designed to isolate against
- [Get started with .NET AI and the Model Context Protocol](https://learn.microsoft.com/dotnet/ai/get-started-mcp#develop-with-the-mcp-c-sdk) - Official Microsoft documentation on the MCP architecture, client-server model, and SDK dependencies
- Consideration: The interface deliberately avoids referencing `ModelContextProtocol.*` types. This means the abstraction implementation (PH8-T03) will be the only code that imports the MCP SDK namespaces. When the SDK changes, only PH8-T03's implementation needs updating — all tool classes, registration calls, and invocation logic remain untouched.
- Consideration: Using `object?` as the return type for `InvokeToolAsync` provides maximum flexibility but requires runtime type checking by callers. An alternative would be to use a generic result wrapper (e.g., `McpToolResult<T>`), but this adds complexity at the interface level. The simpler `object?` approach is preferred since tool results are already structured as DTOs elsewhere in the codebase.
- Evaluation: Three methods (`RegisterToolType`, `InvokeToolAsync`, `GetRegisteredToolNames`) cover the core operations needed by the application: registering tools at startup, invoking them on demand, and introspecting available tools. Adding more methods (e.g., resource registration, prompt registration) would over-engineer the interface for current requirements. These can be added later if needed.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, Interface Abstraction Pattern
