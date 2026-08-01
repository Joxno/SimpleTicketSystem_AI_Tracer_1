# Map MCP Errors to ProblemDetails Format

## Ticket ID
PH8-T13

## Ticket Title
Ensure All MCP Tool Error Responses Are Structured as RFC 7807 ProblemDetails-Compatible JSON

## Description & Scope

Implement error mapping for the MCP server so that all tool errors — whether thrown by the service layer, caught by the MCP SDK, or generated during parameter validation — are returned in a structured format compatible with RFC 7807 ProblemDetails. This ensures AI agents consuming the `/mcp` endpoint can reliably parse failure reasons (e.g., invalid status transitions, circular dependencies, non-existent ticket IDs) from JSON-RPC error responses.

The MCP SDK's default error handling may return raw exception messages or unstructured JSON-RPC error objects. This ticket adds a custom error formatting layer that transforms these into ProblemDetails-compatible structures with the required fields: `type`, `title`, `status`, and `detail`.

**In Scope:**
- Create a custom error handler for MCP tool invocations in [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) or via MCP server configuration
- Map common service-layer exceptions (e.g., invalid status transitions, circular dependencies, ticket not found) to structured ProblemDetails-compatible JSON-RPC error responses
- Ensure the `detail` field contains human-readable explanations and machine-parseable error codes where applicable
- Verify that all six MCP tools (`read_ticket`, `create_ticket`, `update_ticket`, `delete_ticket`, `change_ticket_status`, `search_for_ticket`) return properly structured errors on failure

**Out of Scope:**
- REST API error handling — already covered by PH7-T08 (global ProblemDetails middleware)
- Creating or modifying MCP tool classes — those are defined in PH8-T04 through PH8-T10
- Adding new business logic to the service layer
- Frontend error handling and toast notifications

## Implementation Steps

### Phase 1: Analyze Default MCP SDK Error Behavior

- Step 1. Review the `ModelContextProtocol.AspNetCore` package documentation and source code (if available) to understand how the MCP SDK handles tool invocation errors by default. Check whether exceptions thrown inside `[McpServerTool]` methods are automatically caught and formatted, or if they propagate as raw JSON-RPC error responses.

Look at the NuGet package contents for `ModelContextProtocol.AspNetCore`:
```bash
dotnet list SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package --include-transitive | findstr ModelContextProtocol
```

Also inspect any existing error handling in [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) from PH8-T03 to understand how tool invocations are wrapped.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Define Error Mapping Strategy

- Step 2. Determine the error mapping approach based on the MCP SDK's capabilities. There are two possible strategies:

**Strategy A (Preferred):** If the MCP SDK supports a custom error handler or middleware, register it during `AddMcpServer()` configuration to intercept and reformat all tool errors globally. This provides centralized error handling for all tools without modifying each one individually.

**Strategy B (Fallback):** If no global error hook exists in the MCP SDK, wrap each tool method call inside [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) with a `try/catch` block that catches exceptions and formats them as ProblemDetails-compatible JSON-RPC errors.

Document the chosen strategy in code comments at the top of the error handling implementation for future maintainers to understand why this approach was selected, especially since the MCP SDK is pre-release and may evolve.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Create ProblemDetails Error Formatter Helper

- Step 3. Add a static helper method in [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) (or a dedicated file `McpErrorFormatter.cs` in the same directory) that converts an exception into a ProblemDetails-compatible structure suitable for JSON-RPC error responses:

```csharp
using Microsoft.AspNetCore.Http;

namespace SimpleTicketSystem.Api.McpTools;

/// <summary>
/// Converts exceptions to RFC 7807 ProblemDetails-compatible structures for MCP tool errors.
/// </summary>
static class McpErrorFormatter
{
    public static object FormatAsProblemDetails(Exception exception, int statusCode = 400)
    {
        var type = "https://tools.ietf.org/html/rfc9110#section-15.5.1";
        var title = "Bad Request";

        if (statusCode == 404)
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.5";
            title = "Not Found";
        }
        else if (statusCode >= 500)
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.6.1";
            title = "Internal Server Error";
        }

        return new
        {
            type,
            title,
            status = statusCode,
            detail = exception.Message,
            traceId = System.Diagnostics.Activity.Current?.TraceId.ToString()
        };
    }
}
```

This helper produces a consistent error shape matching the ProblemDetails format defined in SDS section 14. The `traceId` field links errors to OpenTelemetry distributed traces for debugging via Aspire Dashboard.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, best-practices-aspnet-core-telemetry

### Phase 4: Integrate Error Formatting into MCP Abstraction Layer

- Step 4. Modify [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) to wrap tool invocations with error handling that uses `McpErrorFormatter`. If the abstraction layer delegates to individual tool methods, add a generic wrapper:

```csharp
public object InvokeTool(string toolName, object parameters)
{
    try
    {
        // Delegate to actual tool method via SDK or direct invocation
        return _sdk.InvokeTool(toolName, parameters);
    }
    catch (TicketNotFoundException ex)
    {
        return McpErrorFormatter.FormatAsProblemDetails(ex, 404);
    }
    catch (InvalidStatusTransitionException ex)
    {
        return McpErrorFormatter.FormatAsProblemDetails(ex, 400);
    }
    catch (CircularDependencyException ex)
    {
        return McpErrorFormatter.FormatAsProblemDetails(ex, 400);
    }
    catch (Exception ex)
    {
        // Catch-all for unexpected errors — log and return generic error
        _logger.LogError(ex, "Unhandled exception in MCP tool: {ToolName}", toolName);
        return McpErrorFormatter.FormatAsProblemDetails(new Exception("An unexpected error occurred."), 500);
    }
}
```

If the MCP SDK does not expose a direct `InvokeTool` method on the abstraction, adapt this pattern to fit the actual SDK API. The key principle is: catch exceptions at the boundary between tool execution and JSON-RPC response serialization, then format them as ProblemDetails-compatible objects.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, best-practices-aspnet-core-telemetry

### Phase 5: Add Custom Exception Types for Business Rule Errors

- Step 5. Create custom exception classes in [`SimpleTicketSystem.Api/Services/`](SimpleTicketSystem.Api/Services/) (or a dedicated `Exceptions` folder) to represent specific business rule violations that the service layer throws. These enable precise error mapping with correct HTTP status codes:

Create file `SimpleTicketSystem.Api/Services/TicketNotFoundException.cs`:
```csharp
namespace SimpleTicketSystem.Api.Services;

public class TicketNotFoundException : Exception
{
    public int TicketId { get; }

    public TicketNotFoundException(int ticketId)
        : base($"Ticket with ID {ticketId} was not found.")
    {
        TicketId = ticketId;
    }
}
```

Create file `SimpleTicketSystem.Api/Services/InvalidStatusTransitionException.cs`:
```csharp
namespace SimpleTicketSystem.Api.Services;

public class InvalidStatusTransitionException : Exception
{
    public string FromStatus { get; }
    public string ToStatus { get; }

    public InvalidStatusTransitionException(string fromStatus, string toStatus)
        : base($"Cannot transition ticket from '{fromStatus}' to '{toStatus}'. This transition is not allowed.")
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
    }
}
```

Create file `SimpleTicketSystem.Api/Services/CircularDependencyException.cs`:
```csharp
namespace SimpleTicketSystem.Api.Services;

public class CircularDependencyException : Exception
{
    public int[] TicketIds { get; }

    public CircularDependencyException(int[] ticketIds)
        : base($"Circular dependency detected among tickets: {string.Join(", ", ticketIds)}")
    {
        TicketIds = ticketIds;
    }
}
```

These exceptions provide structured error information that `McpErrorFormatter` can use to generate meaningful `detail` messages. The service layer (TicketService from PH6-T02 through PH6-T13) should throw these exceptions instead of generic `InvalidOperationException` or returning ProblemDetails directly, since MCP tools need exception-based error propagation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Update Service Layer to Throw Custom Exceptions

- Step 6. Review [`SimpleTicketSystem.Api/Services/TicketService.cs`](SimpleTicketSystem.Api/Services/TicketService.cs) and update error handling to throw the custom exceptions defined in Step 5 instead of returning ProblemDetails or throwing generic exceptions. For example, in `GetByIdAsync`:

```csharp
// Before (generic):
throw new InvalidOperationException($"Ticket {id} not found");

// After (structured):
throw new TicketNotFoundException(id);
```

Apply this pattern across all service methods:
- `GetByIdAsync` — throw `TicketNotFoundException` on missing ticket
- `ChangeStatusAsync` — throw `InvalidStatusTransitionException` on invalid transition
- `CreateTicketAsync` / `UpdateTicketAsync` — throw `CircularDependencyException` on cycle detection

This ensures the MCP abstraction layer can catch specific exception types and map them to appropriate HTTP status codes (404 for not found, 400 for validation errors).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 7: Build and Verify Compilation

- Step 7. Build the API project to confirm all changes compile correctly:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The new exception classes, error formatter, and updated abstraction layer should integrate cleanly with existing code.

- Relevant Skills: csharp-code-style, troubleshooting-aspnetcore

### Phase 8: Runtime Verification — Test Error Responses for Each Tool

- Step 8. Start the application via Aspire AppHost and test each MCP tool to verify that error responses are properly structured as ProblemDetails-compatible JSON. Use `curl` to send JSON-RPC requests that trigger known errors:

```bash
# Test read_ticket with non-existent ID (should return 404-style ProblemDetails)
curl -X POST http://localhost:<API_PORT>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"read_ticket","params":{"ticketId":99999}}'

# Test change_ticket_status with invalid transition (should return 400-style ProblemDetails)
curl -X POST http://localhost:<API_PORT>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":2,"method":"change_ticket_status","params":{"ticketId":1,"newStatus":"Draft"}}'

# Test create_ticket with circular dependency (should return 400-style ProblemDetails)
curl -X POST http://localhost:<API_PORT>/mcp \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":3,"method":"create_ticket","params":{"name":"Test","dependsOnIds":[1]}}'
```

Verify that each error response contains the required ProblemDetails fields: `type`, `title`, `status`, and `detail`. The JSON-RPC error object should embed these fields in its `error` structure.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 9: Verify Error Responses Don't Interfere with REST API

- Step 9. Confirm that the MCP error mapping does not affect REST API endpoints. The global ProblemDetails handler from PH7-T08 should continue to work for REST API errors independently of the MCP error formatting. Test a REST API endpoint that triggers an error:

```bash
curl http://localhost:<API_PORT>/api/tickets/99999
```

Verify this returns standard ProblemDetails JSON (not wrapped in a JSON-RPC envelope), confirming that the two error handling paths are properly isolated.

- Relevant Skills: troubleshooting-aspnetcore

## Verification

- Verification Step 1. Confirm that `McpErrorFormatter` class exists in [`SimpleTicketSystem.Api/McpTools/`](SimpleTicketSystem.Api/McpTools/) and produces ProblemDetails-compatible output with fields: `type`, `title`, `status`, `detail`, and optionally `traceId`.
- Verification Step 2. Verify that custom exception classes (`TicketNotFoundException`, `InvalidStatusTransitionException`, `CircularDependencyException`) are defined in [`SimpleTicketSystem.Api/Services/`](SimpleTicketSystem.Api/Services/) with descriptive error messages.
- Verification Step 3. Inspect [`SimpleTicketSystem.Api/McpTools/McpAbstraction.cs`](SimpleTicketSystem.Api/McpTools/McpAbstraction.cs) to confirm that tool invocations are wrapped with `try/catch` blocks that catch custom exceptions and format errors using `McpErrorFormatter`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 5. Start the application via AppHost and send JSON-RPC requests to `/mcp` that trigger each error type (not found, invalid transition, circular dependency). Verify all responses contain valid ProblemDetails fields (`type`, `title`, `status`, `detail`) within the JSON-RPC error structure.
- Verification Step 6. Confirm that REST API endpoints still return standard ProblemDetails responses (not wrapped in JSON-RPC), verifying error handling isolation between MCP and REST paths.

## Depends On
PH8-T12 (Register MCP Server in Program.cs with Route Isolation — the MCP server must be registered before adding error formatting), PH7-T08 (Global ProblemDetails Error Handler — establishes the base ProblemDetails infrastructure for the API)

## References
- [Handle errors in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0) - Official Microsoft documentation on ProblemDetails, exception handling middleware, and error response customization
- [RFC 7807 — Problem Details for HTTP APIs](https://datatracker.ietf.org/doc/html/rfc7807) - IETF specification defining the ProblemDetails format including required fields (`type`, `title`, `status`) and optional fields (`detail`, `instance`, extensions)
- [Get started with .NET AI and the Model Context Protocol](https://learn.microsoft.com/dotnet/ai/get-started-mcp#develop-with-the-mcp-c-sdk) - Official Microsoft documentation on MCP C# SDK, including error handling patterns for tool invocations
- Consideration: The MCP SDK is pre-release and its error handling API may change. The abstraction layer (IMcpAbstraction / McpAbstraction from PH8-T02/PH8-T03) is designed to isolate the codebase from SDK changes. Error formatting logic should live inside this abstraction layer so that when the SDK evolves, only the abstraction implementation needs updating — not every tool class.
- Consideration: MCP tools use JSON-RPC transport where errors are returned as part of a JSON-RPC error object (`{"jsonrpc":"2.0","error":{"code":...,"message":"..."}}`). The ProblemDetails fields should be embedded within this structure, either in the `message` field or as additional properties on the error object. The exact embedding strategy depends on MCP SDK version and may require experimentation.
- Evaluation: Using custom exception types (rather than returning error objects directly from tool methods) provides clean separation between business logic and transport-layer formatting. The service layer throws exceptions representing domain errors; the MCP abstraction layer catches them and formats for JSON-RPC; the REST API controller catches them and formats for HTTP ProblemDetails. This dual-format approach reuses the same exception types across both transports.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, MCP Server, Streamable HTTP Transport, ProblemDetails, RFC 7807, JSON-RPC, Custom Exceptions, OpenTelemetry
