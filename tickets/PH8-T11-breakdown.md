# Define JSON Schema for MCP Tool Parameters

## Ticket ID
PH8-T11

## Ticket Title
Define Formal JSON Schema Objects for All Six MCP Tool Parameter Sets

## Description & Scope

Create formal JSON Schema definitions for each of the six MCP tool parameter sets (ReadTicket, CreateTicket, UpdateTicket, DeleteTicket, ChangeStatus, SearchForTicket) to enable AI agent frameworks to auto-generate correct inputs with strict type enforcement. This prevents malformed inputs such as passing a string where an integer `ticketId` is expected, or omitting required fields like `name` in create operations.

The JSON Schema definitions will be generated from strongly-typed .NET parameter DTO classes using `System.Text.Json.Schema.JsonSchemaExporter` (available since .NET 9). These schemas serve as the authoritative type contract for each tool and are consumed by AI agent frameworks during tool discovery to validate inputs before invocation.

**In Scope:**
- Create parameter DTO classes in `SimpleTicketSystem.Api/Mcp/Schemas/` for each of the six MCP tools defining exact parameter shapes, types, required fields, and constraints
- Use `JsonSchemaExporter` to generate JSON Schema documents from these .NET types at application startup
- Register generated schemas with the MCP server configuration so they are available during tool discovery
- Validate that generated schemas correctly represent type constraints (e.g., integer for ticketId, string for name, array of objects for steps)

**Out of Scope:**
- Modifying existing MCP tool method signatures in `TicketMcpTool.cs` — those were defined in PH8-T04 through PH8-T10
- Registering the MCP server in Program.cs (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)

## Implementation Steps

### Phase 1: Create Parameter Schema DTO Classes

- Step 1. Create directory `SimpleTicketSystem.Api/Mcp/Schemas/` for JSON Schema parameter definitions. This directory isolates schema types from tool implementations, maintaining clean separation between protocol contracts and business logic delegation.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/ReadTicketParameters.cs` defining the parameter shape for the `read_ticket` tool. This schema enforces that `ticketId` is a required integer:

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the read_ticket MCP tool.
/// </summary>
public sealed class ReadTicketParameters
{
    /// <summary>
    /// The ID of the ticket to read.
    /// </summary>
    public int TicketId { get; set; }
}
```

The non-nullable `int` type ensures the generated JSON Schema marks this field as required with type "integer". No optional fields exist for this tool — it accepts exactly one parameter.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/CreateTicketParameters.cs` defining the parameter shape for the `create_ticket` tool. This schema enforces that `name` is required while all other fields are optional:

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the create_ticket MCP tool.
/// </summary>
public sealed class CreateTicketParameters
{
    /// <summary>
    /// Short title/name of the ticket (required).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the ticket (optional).
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Initial status (optional, defaults to configured default).
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Implementation steps as array of step objects (optional).
    /// </summary>
    public StepInputDto[]? ImplementationSteps { get; set; }

    /// <summary>
    /// Validation steps as array of step objects (optional).
    /// </summary>
    public StepInputDto[]? ValidationSteps { get; set; }

    /// <summary>
    /// Array of ticket IDs this ticket depends on (optional).
    /// </summary>
    public int[]? DependsOnIds { get; set; }
}

/// <summary>
/// Represents a single step input for creation or update operations.
/// </summary>
public sealed class StepInputDto
{
    /// <summary>
    /// Description of what action must be done (required).
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Comma-separated list of AI skills relevant to the action (optional).
    /// </summary>
    public string? RequiredSkills { get; set; }
}
```

The `StepInputDto` class is defined alongside `CreateTicketParameters` since it is shared with `UpdateTicketParameters`. The non-nullable `string Name` ensures JSON Schema marks it as required. Nullable properties (`string?`, `int[]?`) are correctly represented as optional in the generated schema.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/UpdateTicketParameters.cs` defining the parameter shape for the `update_ticket` tool. Unlike create, all fields are optional (partial update semantics):

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the update_ticket MCP tool.
/// All fields are optional to support partial update semantics.
/// </summary>
public sealed class UpdateTicketParameters
{
    /// <summary>
    /// The ID of the ticket to update (required).
    /// </summary>
    public int TicketId { get; set; }

    /// <summary>
    /// Short title/name of the ticket (optional — partial update).
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Detailed description of the ticket (optional).
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// New status (optional).
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Implementation steps as array of step objects (optional).
    /// </summary>
    public StepInputDto[]? ImplementationSteps { get; set; }

    /// <summary>
    /// Validation steps as array of step objects (optional).
    /// </summary>
    public StepInputDto[]? ValidationSteps { get; set; }

    /// <summary>
    /// Array of ticket IDs this ticket depends on (optional).
    /// </summary>
    public int[]? DependsOnIds { get; set; }
}
```

Only `TicketId` is non-nullable (required) since it identifies the target ticket. All other fields are nullable, reflecting partial update semantics where omitted fields retain their existing values — matching the API PUT endpoint behavior documented in SDS Section 6.1.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 5. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/DeleteTicketParameters.cs` defining the parameter shape for the `delete_ticket` tool:

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the delete_ticket MCP tool.
/// </summary>
public sealed class DeleteTicketParameters
{
    /// <summary>
    /// The ID of the ticket to delete.
    /// </summary>
    public int TicketId { get; set; }
}
```

Simplest schema — a single required integer parameter identifying the ticket to remove.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 6. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/ChangeStatusParameters.cs` defining the parameter shape for the `change_ticket_status` tool:

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the change_ticket_status MCP tool.
/// </summary>
public sealed class ChangeStatusParameters
{
    /// <summary>
    /// The ID of the ticket to update status for.
    /// </summary>
    public int TicketId { get; set; }

    /// <summary>
    /// New status value (must be a valid configured status).
    /// </summary>
    public string NewStatus { get; set; } = string.Empty;
}
```

Both parameters are required — the ticket to modify and the target status. The non-nullable `string` for `NewStatus` ensures it is marked as required in JSON Schema. Status validation (checking against configured transitions) occurs in the service layer, not at the schema level.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 7. Create the file `SimpleTicketSystem.Api/Mcp/Schemas/SearchForTicketParameters.cs` defining the parameter shape for the `search_for_ticket` tool:

```csharp
namespace SimpleTicketSystem.Api.Mcp.Schemas;

/// <summary>
/// JSON Schema parameters for the search_for_ticket MCP tool.
/// </summary>
public sealed class SearchForTicketParameters
{
    /// <summary>
    /// Search term to match against ticket names and descriptions.
    /// </summary>
    public string Query { get; set; } = string.Empty;
}
```

A single required string parameter for the search keyword. The non-nullable `string` ensures it is marked as required in JSON Schema.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Generate and Register JSON Schemas with MCP Server

- Step 8. Create the file `SimpleTicketSystem.Api/Mcp/JsonSchemaProvider.cs` that uses `System.Text.Json.Schema.JsonSchemaExporter` to generate JSON Schema documents from the parameter DTO types at application startup:

```csharp
using System.Text.Json;
using System.Text.Json.Schema;

namespace SimpleTicketSystem.Api.Mcp;

/// <summary>
/// Generates JSON Schema documents for MCP tool parameters from .NET types.
/// </summary>
public static class JsonSchemaProvider
{
    private static readonly JsonSerializerOptions _options = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    /// <summary>
    /// Generates a JSON Schema document for the specified parameter type.
    /// </summary>
    public static string GenerateSchema<T>()
    {
        var schema = JsonSchemaExporter.GetJsonSchema(typeof(T), _options);
        return schema.ToJsonString();
    }

    /// <summary>
    /// Generates JSON Schema documents for all MCP tool parameter types.
    /// </summary>
    public static Dictionary<string, string> GenerateAllSchemas()
    {
        return new Dictionary<string, string>
        {
            ["read_ticket"] = GenerateSchema<Schemas.ReadTicketParameters>(),
            ["create_ticket"] = GenerateSchema<Schemas.CreateTicketParameters>(),
            ["update_ticket"] = GenerateSchema<Schemas.UpdateTicketParameters>(),
            ["delete_ticket"] = GenerateSchema<Schemas.DeleteTicketParameters>(),
            ["change_ticket_status"] = GenerateSchema<Schemas.ChangeStatusParameters>(),
            ["search_for_ticket"] = GenerateSchema<Schemas.SearchForTicketParameters>()
        };
    }
}
```

`JsonSchemaExporter` is part of `System.Text.Json.Schema` (built into .NET 9+). It inspects the .NET type metadata and produces a valid JSON Schema draft document reflecting property types, nullability, required fields, and array structures. The generated schemas include `$schema`, `type`, `properties`, and `required` keywords conforming to the JSON Schema specification.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

- Step 9. In `SimpleTicketSystem.Api/Program.cs`, call `JsonSchemaProvider.GenerateAllSchemas()` during application startup to pre-generate all schemas and log them for verification. Add this after MCP server registration (to be added in PH8-T12):

```csharp
// Generate JSON Schema definitions for all MCP tool parameters
var schemas = JsonSchemaProvider.GenerateAllSchemas();
foreach (var (toolName, schema) in schemas)
{
    logger.LogInformation("JSON Schema for {Tool}: {Schema}", toolName, schema);
}
```

This logs each generated schema at startup for debugging and verification. The schemas are available as a dictionary that can be exposed to the MCP server configuration or served via an endpoint if needed by AI agent frameworks during tool discovery.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 10. Add the `System.Text.Json.Schema` NuGet package if not already present (required for `JsonSchemaExporter`). Check if it is included in .NET 10 shared framework or needs explicit reference:

```bash
dotnet add SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package System.Text.Json.Schema
```

Note: `System.Text.Json.Schema` may be included in the .NET 10 shared framework. If compilation succeeds without the package, this step can be skipped. Run a test build first to determine if it is needed.

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 11. Build the Api project to confirm all schema classes and the `JsonSchemaProvider` compile without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors and zero warnings. The schema classes depend on `StepInputDto` which is defined in the same namespace (`SimpleTicketSystem.Api.Mcp.Schemas`). The `JsonSchemaProvider` depends on `System.Text.Json.Schema` available in .NET 9+.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 4: Schema Validation and Verification

- Step 12. Verify the generated JSON Schemas are valid by inspecting startup logs. Start the application via AppHost and check that each tool's schema is logged correctly:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Verify in the console output or Aspire Dashboard logs that six JSON Schema entries are logged (one per tool). Each schema should include:
- `$schema` keyword pointing to a JSON Schema draft version
- `type: "object"` at the root level
- `properties` object with each parameter defined by name, type, and description
- `required` array listing non-nullable properties

- Relevant Skills: aspire-getting-started-project-setup

- Step 13. Validate schema correctness for key constraints by inspecting logged output or programmatically verifying specific schemas:

```csharp
// Verify ReadTicketParameters schema requires ticketId as integer
var readSchema = JsonSchemaProvider.GenerateSchema<Schemas.ReadTicketParameters>();
var readNode = System.Text.Json.JsonDocument.Parse(readSchema).RootElement;

// Confirm required array includes "ticketId"
var required = readNode.GetProperty("required").EnumerateArray()
    .Select(n => n.GetString())
    .ToList();
Debug.Assert(required.Contains("ticketId"));

// Confirm ticketId type is "integer"
var ticketIdType = readNode.GetProperty("properties")
    .GetProperty("ticketId")
    .GetProperty("type")
    .GetString();
Debug.Assert(ticketIdType == "integer");
```

Verify these constraints across all six schemas:
- `ReadTicketParameters`: `ticketId` is required integer
- `CreateTicketParameters`: `name` is required string; steps are arrays of objects with `content` (required) and `requiredSkills` (optional)
- `UpdateTicketParameters`: only `ticketId` is required; all other fields optional
- `DeleteTicketParameters`: `ticketId` is required integer
- `ChangeStatusParameters`: both `ticketId` and `newStatus` are required
- `SearchForTicketParameters`: `query` is required string

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Confirm that six parameter schema classes exist in `SimpleTicketSystem.Api/Mcp/Schemas/`: `ReadTicketParameters.cs`, `CreateTicketParameters.cs`, `UpdateTicketParameters.cs`, `DeleteTicketParameters.cs`, `ChangeStatusParameters.cs`, and `SearchForTicketParameters.cs`.
- Verification Step 2. Verify that `JsonSchemaProvider.cs` exists in `SimpleTicketSystem.Api/Mcp/` and compiles without errors, with the `GenerateAllSchemas()` method returning schemas for all six tools.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 4. Start the application via AppHost and verify that startup logs contain JSON Schema entries for all six MCP tools, with correct type enforcement (integer for ticketId, string for name/query, array of objects for steps).
- Verification Step 5. Programmatically validate at least two schemas (e.g., `CreateTicketParameters` and `ReadTicketParameters`) to confirm the `required` keyword correctly identifies non-nullable properties and property types match expectations (integer vs string vs array).

## Depends On
PH8-T10 (Implement SearchForTicket MCP Tool — completes all six tool method implementations; JSON Schema definitions are built on top of these established tools)

## References
- [JSON schema exporter](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/extract-schema) - Official .NET documentation for `JsonSchemaExporter` showing how to extract JSON Schema documents from .NET types using `JsonSerializerOptions` or `JsonTypeInfo`
- [JSON Schema Specification](https://json-schema.org/) - The formal specification defining the structure, keywords, and validation rules of JSON Schema documents
- Consideration: The parameter schema DTOs are intentionally separate from the existing API DTOs (`CreateTicketRequestDto`, `UpdateTicketRequestDto`) to avoid coupling MCP protocol contracts with REST API request shapes. While they share similar structures, the MCP tool parameters may evolve independently (e.g., different naming conventions for AI agent consumption).
- Consideration: `JsonSchemaExporter` generates schemas based on .NET type metadata including nullability information. This means the generated JSON Schema accurately reflects required vs optional fields without manual annotation — non-nullable properties appear in the `required` array, and nullable types are not included.
- Evaluation: Using `System.Text.Json.Schema.JsonSchemaExporter` (built into .NET 9+) over third-party libraries like NJsonSchema avoids an additional dependency and leverages the same serialization metadata used by System.Text.Json throughout the application, ensuring consistency between schema definitions and actual JSON serialization behavior.

## Technology
C#, .NET 10, ASP.NET Core, ModelContextProtocol.AspNetCore, MCP Server, JSON Schema, System.Text.Json.Schema, JsonSchemaExporter, Type Metadata, Parameter Validation
