# Register Frontend Project in AppHost.cs

## Ticket ID
PH9-T02

## Ticket Title
Register the SimpleTicketSystem.Frontend Blazor WASM Project in the Aspire AppHost with Port Configuration

## Description & Scope

Add or verify the registration of `SimpleTicketSystem.Frontend` as a Blazor WebAssembly project resource in the Aspire AppHost. This ensures that when the AppHost starts via `dotnet run`, the Blazor frontend is launched automatically alongside the API, with proper port allocation and endpoint configuration. The frontend must be registered after the API (PH9-T01) so it can reference the API's endpoint for HTTP communication.

The current `Program.cs` in AppHost already contains a frontend registration line using `AddBlazorWasmProject<Projects.SimpleTicketSystem_Frontend>("frontend")`. This ticket verifies that configuration is correct, ensures proper port settings are applied, and confirms the frontend can resolve the API's base URL through Aspire's resource reference mechanism.

**In Scope:**
- Verify or add `AddProject<Projects.Frontend>()` or equivalent Blazor WASM registration in `SimpleTicketSystem.AppHost/Program.cs`
- Configure HTTP endpoint with appropriate port settings for the frontend project
- Ensure the frontend resource references the API resource using `.WithReference(api)` so that the API base URL is injected into the frontend's configuration
- Verify that the AppHost builds and starts both the API and Frontend successfully together

**Out of Scope:**
- Registering the API project (PH9-T01)
- Configuring connection string injection for the API (PH9-T03)
- Dashboard integration verification (PH9-T04)
- Modifying frontend project code or configuration — this ticket only touches AppHost orchestration

## Implementation Steps

### Phase 1: Verify Frontend Project Reference in AppHost

- Step 1. Check that the AppHost project has an implicit project reference to `SimpleTicketSystem.Frontend`. Open `SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify it contains a `<ProjectReference>` element:

```xml
<ProjectReference Include="..\SimpleTicketSystem.Frontend\SimpleTicketSystem.Frontend.csproj" />
```

If this reference is missing, add it using the .NET CLI:

```bash
dotnet add SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj reference SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

This project reference enables the use of `Projects.SimpleTicketSystem_Frontend` as a generic type parameter in `AddProject<T>()`. Aspire generates this static class automatically when project references are present.

- Relevant Skills: aspire-getting-started-project-setup, setup-dotnet-project

### Phase 2: Verify or Add Frontend Project Registration in Program.cs

- Step 2. Open `SimpleTicketSystem.AppHost/Program.cs` and verify that the frontend project is registered using a Blazor WASM-specific registration method. The existing line should look like this:

```csharp
var frontend = builder.AddProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(api);
```

Or, if using the Aspire Blazor WASM integration helper:

```csharp
var frontend = builder.AddBlazorWasmProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(api);
```

If the registration does not exist, add it after the API project registration. If it already exists but uses different naming (e.g., `t_Frontend` variable name), verify that the resource name string (`"frontend"`) is consistent and will be used by downstream resources for endpoint resolution. The key requirement is that `.WithReference(api)` is present so Aspire injects the API's base URL into the frontend's configuration.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 3: Configure HTTP Endpoint with Port Settings for Frontend

- Step 3. Add explicit port configuration to the frontend project registration using `.WithHttpEndpoint()`. This ensures predictable port allocation during development and provides a named endpoint that can be referenced by other resources:

```csharp
var frontend = builder.AddProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(api)
    .WithHttpEndpoint(name: "https", port: null);
```

The `port: null` parameter lets Aspire auto-assign an available port, which is the recommended default for local development. The endpoint name `"https"` matches the scheme expected by the frontend project's launch settings. If a fixed port is preferred (e.g., for debugging), replace `null` with a specific port number like `5002`.

If using `AddBlazorWasmProject`, the equivalent configuration is:

```csharp
var frontend = builder.AddBlazorWasmProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(api)
    .WithHttpEndpoint(name: "https", port: null);
```

If the existing registration already includes `.WithHttpEndpoint()`, verify that the configuration is appropriate and make no changes if it matches the above pattern.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 4: Verify API Reference Chain is Correct

- Step 4. Ensure that the frontend registration uses `.WithReference(api)` where `api` is the variable from the API project registration in PH9-T01. This creates a dependency chain: Aspire will inject the API's base URL into the frontend's configuration, enabling the Blazor WASM app to resolve its backend endpoint at runtime without hard-coded URLs.

Open `SimpleTicketSystem.AppHost/Program.cs` and verify that the variable name used in `.WithReference(...)` matches the variable declared for the API project registration. For example:

```csharp
var api = builder.AddProject<Projects.SimpleTicketSystem_Api>("api")
    .WithHttpEndpoint(name: "https", port: null);

var frontend = builder.AddProject<Projects.SimpleTicketSystem_Frontend>("frontend")
    .WithReference(api)
    .WithHttpEndpoint(name: "https", port: null);
```

The `.WithReference(api)` call tells Aspire to inject the API's endpoint URL as a configuration value that the frontend can consume via its `HttpClient` named client setup.

- Relevant Skills: aspire-getting-started-project-setup, best-practices-blazor-wasm-api-backend

### Phase 5: Verify AppHost Builds Successfully

- Step 5. Build the AppHost project to confirm that all references resolve correctly and the program compiles without errors:

```bash
dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

The build must succeed with zero compilation errors. This verifies that `Projects.SimpleTicketSystem_Frontend` is accessible as a generic type parameter and that both `AddProject<T>()` calls compile correctly with their endpoint configurations.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Both Resources Start via AppHost

- Step 6. Run the AppHost to verify that both the API and Frontend projects start successfully alongside the dashboard:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Observe the console output for confirmation that both the `api` and `frontend` resources have started. The Aspire dashboard should show both resources in a healthy state. Verify that the frontend is accessible by checking the endpoint URL printed in the console logs (e.g., `https://localhost:5002`). You can test with a browser or HTTP request:

```bash
curl -k https://localhost:<frontend-port>
```

Replace `<frontend-port>` with the actual port shown in the AppHost output. The Blazor WASM application should load, confirming the frontend is running and accessible.

- Relevant Skills: aspire-getting-started-project-setup

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.AppHost/Program.cs` to confirm that the frontend project is registered with `.WithReference(api)` linking it to the API resource, and that `.WithHttpEndpoint()` is configured for port allocation.
- Verification Step 3. Run the AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify that both the API and Frontend resources start successfully (check console output for "api" and "frontend" resource status).
- Verification Step 4. Access the frontend endpoint URL shown in the console to confirm the Blazor WASM application loads correctly in a browser or responds to HTTP requests.

## Depends On
PH9-T01 (Register Api Project in AppHost.cs — the API must be registered first so the frontend can reference its endpoint via `.WithReference(api)`)

## References
- [What is the AppHost?](https://aspire.dev/app-host/what-is-the-apphost/) - Official Aspire documentation explaining how `AddProject<T>()` works, resource naming, and endpoint configuration with dependency chains
- [Aspire Getting Started](https://aspire.dev/get-started/first-app/?lang=csharp) - Step-by-step guide for setting up an AppHost with project resources including frontend-backend wiring
- Consideration: The Blazor WASM frontend uses HTTPS endpoints by default (configured in `launchSettings.json`). The AppHost should respect this scheme when allocating endpoints. Using `.WithHttpEndpoint(name: "https")` ensures the correct protocol is used.
- Consideration: Port auto-allocation (`port: null`) prevents port conflicts during development but means the endpoint URL changes between runs. Aspire's resource reference mechanism (`.WithReference(api)`) resolves the correct API URL automatically at runtime, so this is not a problem for configuration injection.
- Evaluation: Using `AddProject<T>()` over `AddExecutable()` or container-based hosting ensures hot reload support during development and simplifies the local development workflow by leveraging the .NET build pipeline directly. For Blazor WASM projects, Aspire may provide a specialized `AddBlazorWasmProject<T>()` helper that handles additional configuration automatically; verify availability in the current Aspire version.

## Technology
C#, .NET 10, Azure Aspire, Blazor WebAssembly, ASP.NET Core Minimal API
