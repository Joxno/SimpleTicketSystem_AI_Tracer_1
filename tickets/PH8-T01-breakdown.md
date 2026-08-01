# Add MCP SDK NuGet Package to API Project

## Ticket ID
PH8-T01

## Ticket Title
Add the ModelContextProtocol.AspNetCore Pre-Release NuGet Package to the SimpleTicketSystem.Api Project

## Description & Scope

Add the `ModelContextProtocol.AspNetCore` pre-release NuGet package as a dependency in the `SimpleTicketSystem.Api` project. This package provides the ASP.NET Core integration for the Model Context Protocol (MCP) server SDK, enabling the API to expose callable tools over a streamable HTTP transport at `/mcp`. The MCP SDK is maintained jointly by Microsoft, Anthropic, and the MCP open protocol organization, and it depends on `Microsoft.Extensions.AI` libraries.

This ticket focuses solely on adding the package reference — no code changes, registration, or tool definitions are included in this ticket. Those follow in subsequent PH8 tickets (PH8-T02 through PH8-T13). The goal is to establish the dependency so that downstream tickets can use the MCP SDK types and attributes without friction.

**In Scope:**
- Add `ModelContextProtocol.AspNetCore` as a pre-release NuGet package reference to `SimpleTicketSystem.Api.csproj`
- Verify the package restores successfully without version conflicts against existing dependencies (especially .NET 10 shared framework packages)
- Confirm that the MCP SDK types are available for compilation in subsequent tickets

**Out of Scope:**
- Registering the MCP server in Program.cs (PH8-T12)
- Creating tool classes or abstraction layers (PH8-T02 through PH8-T11)
- Configuring routes, error handling, or JSON schemas for MCP tools

## Implementation Steps

### Phase 1: Add NuGet Package Reference

- Step 1. Open a terminal in the project root and add the `ModelContextProtocol.AspNetCore` pre-release package to the Api project using the .NET CLI:

```bash
dotnet add SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package ModelContextProtocol.AspNetCore --prerelease
```

The `--prerelease` flag is required because `ModelContextProtocol.AspNetCore` is currently a pre-release package. Without this flag, the .NET CLI will not find or install the latest available version. This command modifies `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` by adding a `<PackageReference>` element with the resolved version number.

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Verify Package Restoration

- Step 2. After adding the package, restore all packages in the solution to verify there are no dependency conflicts:

```bash
dotnet restore SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

This command resolves transitive dependencies and downloads the package. The MCP SDK depends on `Microsoft.Extensions.AI` libraries, which may introduce additional packages. Verify that the restore completes without errors or warnings about version conflicts. Pay special attention to any conflicts with existing packages like `Microsoft.AspNetCore.OpenApi` (Version 10.0.10) already present in the project.

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 3: Verify Package Reference in Project File

- Step 3. Inspect `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` to confirm that a `<PackageReference>` for `ModelContextProtocol.AspNetCore` was added with a pre-release version suffix (e.g., `-alpha`, `-beta`, or `-rc`). The entry should appear in the existing `<ItemGroup>` alongside other package references:

```xml
<PackageReference Include="ModelContextProtocol.AspNetCore" Version="<version>-<prerelease-suffix>" />
```

Verify that the version string includes a pre-release identifier, confirming that the `--prerelease` flag was effective. The exact version number will depend on the latest available release at the time of installation.

- Relevant Skills: setup-dotnet-project

### Phase 4: Verify Build Succeeds with New Dependency

- Step 4. Build the Api project to confirm that the new package integrates cleanly with existing dependencies and the project compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. At this stage, no code references the MCP SDK yet — the build verifies only that the package is compatible with the .NET 10 target framework and does not conflict with existing packages (`Microsoft.AspNetCore.OpenApi`, `Microsoft.OpenApi`, ServiceDefaults project reference).

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet restore SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero errors or dependency conflict warnings in the output.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` to confirm a `<PackageReference Include="ModelContextProtocol.AspNetCore" ... />` entry exists with a pre-release version suffix (e.g., `-alpha`, `-beta`, `-rc`).
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The project should compile cleanly even though no code yet references the MCP SDK types.
- Verification Step 4. Optionally, verify that key MCP SDK types are available by adding a temporary using directive in any Api source file: `using ModelContextProtocol.Server;`. If the type resolves without error during build, the package is correctly installed and accessible.

## Depends On
PH7-T09 (Configure CORS in Program.cs — establishes the API pipeline before introducing MCP server integration)

## References
- [Get started with .NET AI and the Model Context Protocol](https://learn.microsoft.com/dotnet/ai/get-started-mcp#develop-with-the-mcp-c-sdk) - Official Microsoft documentation on the MCP C# SDK, including installation instructions and dependency information
- [ModelContextProtocol.AspNetCore NuGet Package](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/) - NuGet page showing available versions, dependencies, and release notes for the ASP.NET Core MCP server integration package
- [MCP C# SDK GitHub Repository](https://github.com/modelcontextprotocol/csharp-sdk) - Source repository for the official MCP C# SDK maintained by Microsoft, Anthropic, and the MCP organization
- Consideration: The MCP SDK is a pre-release package. Its API surface may change between versions. The implementation plan (PH8-T02 through PH8-T13) accounts for this by introducing an abstraction layer (`IMcpAbstraction`) to isolate the codebase from SDK changes, minimizing rework if the SDK evolves.
- Consideration: Pre-release packages should be pinned to a specific version rather than using floating versions. The `dotnet add package --prerelease` command pins the exact installed version in the `.csproj`, which is the correct behavior for stability.
- Evaluation: Using `ModelContextProtocol.AspNetCore` (the ASP.NET Core integration) instead of the base `ModelContextProtocol` SDK provides built-in DI integration, HTTP transport support via `WithHttpTransport()`, and automatic tool discovery with `[McpServerToolType]`. This reduces boilerplate compared to building an MCP server from scratch using the core SDK.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, NuGet, Azure Aspire
