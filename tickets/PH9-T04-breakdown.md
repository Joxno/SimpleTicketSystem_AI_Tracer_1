# Enable Aspire Dashboard Integration for Telemetry Visibility

## Ticket ID
PH9-T04

## Ticket Title
Enable Aspire Dashboard Integration by Configuring OTLP Telemetry Export in API and Frontend Projects

## Description & Scope

Ensure that both the `SimpleTicketSystem.Api` and `SimpleTicketSystem.Frontend` projects export telemetry (logs, traces, metrics) via OpenTelemetry OTLP protocol to the Aspire Dashboard. Currently, the ServiceDefaults library provides the [`AddServiceDefaults()`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:19) extension method that configures logging, tracing, and metrics with conditional OTLP exporters. However, neither project calls this method in their `Program.cs`, so telemetry data is not being sent to the dashboard.

This ticket adds the ServiceDefaults integration to both projects and verifies that structured logs, distributed traces, and runtime metrics appear correctly in the Aspire Dashboard when running via AppHost.

**In Scope:**
- Add `AddServiceDefaults()` call to `SimpleTicketSystem.Api/Program.cs`
- Verify the API project receives the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable from AppHost at runtime (Aspire sets this automatically)
- Confirm that the Blazor gateway in AppHost already has OTLP exporter configured for frontend telemetry
- Start the full application via AppHost and verify all three telemetry types are visible in the dashboard

**Out of Scope:**
- Adding custom metrics or traces beyond what ServiceDefaults provides (future enhancement)
- Browser/client-side telemetry collection (not required for this phase)
- Dashboard security hardening (development-only access is acceptable)
- Configuring external OTLP collectors like Grafana, Seq, or Prometheus

## Implementation Steps

### Phase 1: Add ServiceDefaults to API Project

- Step 1. Open `SimpleTicketSystem.Api/Program.cs` and add a call to [`AddServiceDefaults()`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:19) immediately after creating the web application builder. This enables OpenTelemetry logging, tracing, and metrics with OTLP export for the API project. Change the file from:

```csharp
var t_Builder = WebApplication.CreateBuilder(args);

// Add services to the container.
t_Builder.Services.AddOpenApi();
```

to:

```csharp
var t_Builder = WebApplication.CreateBuilder(args);

// Configure ServiceDefaults (OpenTelemetry, health checks, resilience)
t_Builder.AddServiceDefaults();

// Add services to the container.
t_Builder.Services.AddOpenApi();
```

The `AddServiceDefaults()` method is available because the API project already has a `<ProjectReference>` to `SimpleTicketSystem.ServiceDefaults` in its `.csproj`. This method internally calls [`ConfigureLoggingOpenTelemetry`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:37), [`ConfigureTracingOpenTelemetry`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:51), and [`ConfigureMetricsOpenTelemetry`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:70). Each of these checks for the `OTEL_EXPORTER_OTLP_ENDPOINT` configuration key, which Aspire sets automatically when running under AppHost.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style, best-practices-aspnet-core-telemetry

### Phase 2: Verify AppHost OTLP Configuration for API

- Step 2. Inspect `SimpleTicketSystem.AppHost/Program.cs` to confirm that the API project registration will receive the OTLP endpoint configuration from Aspire automatically. The existing line:

```csharp
var t_Api = t_Builder.AddProject<Projects.SimpleTicketSystem_Api>("api");
```

is sufficient because `AddProject<T>()` automatically configures the downstream project with the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable pointing to the Aspire Dashboard's OTLP ingestion endpoint. No additional configuration is needed on the AppHost side for telemetry collection from project resources.

- Relevant Skills: aspire-getting-started-project-setup

### Phase 3: Verify Frontend Telemetry via Blazor Gateway

- Step 3. Inspect `SimpleTicketSystem.AppHost/Program.cs` to confirm that the Blazor gateway is already configured with OTLP export. The existing code includes:

```csharp
t_Builder.AddBlazorGateway("gateway")
    .WithExternalHttpEndpoints()
    .WithOtlpExporter(OtlpProtocol.HttpProtobuf)
    .WithBlazorClientApp(t_Frontend);
```

The `.WithOtlpExporter(OtlpProtocol.HttpProtobuf)` call ensures that the gateway process exports its own telemetry to the dashboard. The Blazor WebAssembly frontend itself runs in the browser and does not produce server-side OTLP telemetry, which is expected behavior. The gateway acts as a proxy and its traces will capture HTTP requests flowing through it.

- Relevant Skills: aspire-getting-started-project-setup

### Phase 4: Build Solution to Confirm Compilation

- Step 4. Build the entire solution to verify that the `AddServiceDefaults()` call compiles correctly and all references resolve:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that the ServiceDefaults extension method is accessible from the API project, the OTLP configuration keys are valid, and no dependency conflicts exist between OpenTelemetry packages in the API and ServiceDefaults projects.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Run AppHost and Verify Dashboard Telemetry

- Step 5. Start the Aspire AppHost to launch all resources including the dashboard:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

The console will display a URL for the Aspire Dashboard (e.g., `https://localhost:17213/login?t=...`). Open this URL in a browser and authenticate using the token from the console. Then verify each telemetry type:

- **Structured Logs:** Navigate to the Structured logs page. Confirm that log entries appear from both the `api` resource (e.g., ASP.NET Core startup logs, request processing) and the `gateway` resource. Filter by resource name to isolate API-specific logs.
- **Traces:** Navigate to the Traces page. Make a few HTTP requests to the API (e.g., hit `/health` or `/alive` endpoint). Confirm that traces appear with spans showing the request flow through the ASP.NET Core pipeline. Each trace should be prefixed with `api.` indicating it originated from the API resource.
- **Metrics:** Navigate to the Metrics page. Select the `api` meter and verify that built-in metrics like `http.request.duration`, `http.active`, and runtime metrics (GC, CPU) are visible as charts or tables.

- Relevant Skills: aspire-getting-started-project-setup, best-practices-aspnet-core-telemetry

### Phase 6: Verify Health Check Endpoints Expose Telemetry-Friendly Filtering

- Step 6. Confirm that the health check and aliveness endpoints defined in ServiceDefaults are excluded from tracing to reduce noise. The [`ConfigureTracingOpenTelemetry`](SimpleTicketSystem.ServiceDefaults/Extensions.cs:51) method already filters out requests to `/health` and `/alive` via `AddAspNetCoreInstrumentation()`'s filter delegate. Verify this by checking the Traces page in the dashboard after hitting these endpoints repeatedly, and confirming that no traces are generated for them.

- Relevant Skills: best-practices-aspnet-core-telemetry

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Program.cs` to confirm that `t_Builder.AddServiceDefaults()` is called after `WebApplication.CreateBuilder(args)` and before any service registration.
- Verification Step 3. Run the AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and confirm it starts without errors, with all resources reaching a Running state in the dashboard.
- Verification Step 4. Open the Aspire Dashboard and navigate to the Structured logs page; verify that log entries from the `api` resource are present and include ASP.NET Core startup messages.
- Verification Step 5. Navigate to the Traces page, make an HTTP request to the API (e.g., `GET /health`), and confirm a trace appears with spans prefixed by `api.` showing the request processing pipeline.
- Verification Step 6. Navigate to the Metrics page, select the `api` meter, and verify that at least one metric chart renders data (e.g., `http.request.duration` or runtime metrics).

## Depends On
PH9-T03 (Configure Connection String Injection — both projects must be fully registered and configured in AppHost before enabling telemetry integration)

## References
- [Aspire Dashboard Monitoring Pages](https://aspire.dev/dashboard/explore-the-dashboard/) - Official documentation for the Aspire dashboard features including structured logs, traces, metrics, and exemplars
- [OpenTelemetry OTLP Exporter](https://learn.microsoft.com/dotnet/core/diagnostics/opentelemetry-configuration) - How .NET OpenTelemetry integrates with OTLP protocol for exporting telemetry data
- Consideration: The ServiceDefaults OTLP exporter is conditional on the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable. When running the API standalone (without AppHost), this variable is not set, so telemetry falls back to console-only output. This is intentional and prevents errors when developing outside of Aspire orchestration.
- Consideration: The Blazor WebAssembly frontend runs in the browser and cannot export OTLP telemetry directly. Server-side telemetry for frontend requests is captured by the gateway proxy instead, which is why `.WithOtlpExporter()` is applied to the gateway resource.
- Evaluation: Using the centralized ServiceDefaults approach ensures consistent telemetry configuration across all projects. Adding `AddServiceDefaults()` in each project's Program.cs provides a single point of change if OpenTelemetry settings need updating later.

## Technology
C#, .NET 10, Azure Aspire, OpenTelemetry, OTLP, ASP.NET Core Minimal API, Blazor WebAssembly, SQLite
