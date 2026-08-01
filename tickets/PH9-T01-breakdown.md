# Register Api Project in AppHost.cs

## Ticket ID
PH9-T01

## Ticket Title
Register the SimpleTicketSystem.Api Project in the Aspire AppHost with Port Configuration

## Description & Scope

Add or verify the registration of `SimpleTicketSystem.Api` as a project resource in the Aspire AppHost using `AddProject<Projects.Api>()`. This ensures that when the AppHost starts via `dotnet run`, the API service is launched automatically with proper port allocation and endpoint configuration. The API project must be registered before any dependent resources (like the Frontend or Scalar API reference) can reference it, making this a foundational step for Phase 9 orchestration.

The current `Program.cs` in AppHost already contains an API registration line (`var t_Api = t_Builder.AddProject<Projects.SimpleTicketSystem_Api>("api")`). This ticket verifies that configuration is correct and adds explicit port configuration if needed to ensure predictable endpoint behavior during development and deployment.

**In Scope:**
- Verify or add `AddProject<Projects.SimpleTicketSystem_Api>()` call in `SimpleTicketSystem.AppHost/Program.cs`
- Configure HTTP endpoint with appropriate port settings for the API project
- Ensure the API resource is named consistently (e.g., `"api"`) so that downstream resources can reference it by name
- Verify that the AppHost builds and starts the API successfully

**Out of Scope:**
- Registering the Frontend project (PH9-T02)
- Configuring connection string injection (PH9-T03)
- Dashboard integration verification (PH9-T04)
- Modifying API project code or configuration — this ticket only touches AppHost orchestration

## Implementation Steps

### Phase 1: Verify Existing Projects Implicit Reference

- Step 1. Check that the AppHost project has an implicit project reference to `SimpleTicketSystem.Api`. Open `SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify it contains a `<ProjectReference>` or an implicit reference via the `ImplicitUsings` feature enabled by Aspire:

```xml
<ProjectReference Include="..\SimpleTicketSystem.Api\SimpleTicketSystem.Api.csproj" />
```

If this reference is missing, add it using the .NET CLI:

```bash
dotnet add SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj reference SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

This project reference enables the use of `Projects.SimpleTicketSystem_Api` as a generic type parameter in `AddProject<T>()`. Aspire generates this static class automatically when project references are present.

- Relevant Skills: aspire-getting-started-project-setup, setup-dotnet-project

### Phase 2: Verify or Add API Project Registration in Program.cs

- Step 2. Open `SimpleTicketSystem.AppHost/Program.cs` and verify that the API project is registered using `AddProject<Projects.SimpleTicketSystem_Api>()`. The existing line should look like this:

```csharp
var api = builder.AddProject<Projects.SimpleTicketSystem_Api>("api");
```

If the registration does not exist, add it after creating the distributed application builder. If it already exists but uses a different naming convention (e.g., `"t_Api"` variable name), verify that the resource name string (`"api"`) is consistent and will be used by downstream resources for endpoint resolution.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 3: Configure HTTP Endpoint with Port Settings

- Step 3. Add explicit port configuration to the API project registration using `.WithHttpEndpoint()`. This ensures predictable port allocation during development and provides a named endpoint that other resources can reference:

```csharp
var api = builder.AddProject<Projects.SimpleTicketSystem_Api>("api")
    .WithHttpEndpoint(name: "https", port: null);
```

The `port: null` parameter lets Aspire auto-assign an available port, which is the recommended default for local development. The endpoint name `"https"` matches the scheme expected by the API project's launch settings. If a fixed port is preferred (e.g., for debugging), replace `null` with a specific port number like `5001`.

If the existing registration already includes `.WithHttpEndpoint()`, verify that the configuration is appropriate and make no changes if it matches the above pattern.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 4: Verify AppHost Builds Successfully

- Step 4. Build the AppHost project to confirm that all references resolve correctly and the program compiles without errors:

```bash
dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

The build must succeed with zero compilation errors. This verifies that `Projects.SimpleTicketSystem_Api` is accessible as a generic type parameter and that the `AddProject<T>()` call compiles correctly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify API Starts via AppHost

- Step 5. Run the AppHost to verify that the API project starts successfully alongside the dashboard:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Observe the console output for confirmation that the `api` resource has started. The Aspire dashboard should show the API resource in a healthy state. Verify that the API is accessible by checking the endpoint URL printed in the console logs (e.g., `https://localhost:5001`). You can test with a simple HTTP request:

```bash
curl -k https://localhost:<api-port>/swagger/index.html
```

Replace `<api-port>` with the actual port shown in the AppHost output. The Swagger UI should load, confirming the API is running and accessible.

- Relevant Skills: aspire-getting-started-project-setup

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.AppHost/Program.cs` to confirm that `AddProject<Projects.SimpleTicketSystem_Api>("api")` is present with `.WithHttpEndpoint()` configuration.
- Verification Step 3. Run the AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify that the API resource starts successfully (check console output for "api" resource status).
- Verification Step 4. Access the Swagger UI at the API endpoint URL shown in the console to confirm the API is running and responding to HTTP requests.

## Depends On
PH8-T13 (Map MCP Errors to ProblemDetails Format — completes Phase 8 MCP Server Integration before moving to AppHost orchestration)

## References
- [What is the AppHost?](https://aspire.dev/app-host/what-is-the-apphost/) - Official Aspire documentation explaining how `AddProject<T>()` works, resource naming, and endpoint configuration
- [Aspire Getting Started](https://aspire.dev/get-started/first-app/?lang=csharp) - Step-by-step guide for setting up an AppHost with project resources
- Consideration: The API project uses HTTPS endpoints by default (configured in `launchSettings.json`). The AppHost should respect this scheme when allocating endpoints. Using `.WithHttpEndpoint(name: "https")` ensures the correct protocol is used.
- Consideration: Port auto-allocation (`port: null`) prevents port conflicts during development but means the endpoint URL changes between runs. Downstream resources that reference the API by name (e.g., `WithReference(api)`) will resolve the correct URL automatically, so this is not a problem for Aspire-managed resources.
- Evaluation: Using `AddProject<T>()` over `AddExecutable()` or container-based hosting ensures hot reload support during development and simplifies the local development workflow by leveraging the .NET build pipeline directly.

## Technology
C#, .NET 10, Azure Aspire, ASP.NET Core Minimal API, SQLite, Entity Framework Core
