# Add OpenTelemetry Metrics Setup

## Ticket ID
PH2-T03

## Ticket Title
Add OpenTelemetry Metrics Setup to ServiceDefaults Shared Library

## Description & Scope

Create an extension method in the `SimpleTicketSystem.ServiceDefaults` project that configures OpenTelemetry metrics export with instrumentation for ASP.NET Core, HttpClient, and .NET runtime metrics. This enables metric collection across all services, allowing performance data (request rates, response times, memory usage, GC events, etc.) to appear in the Aspire Dashboard for monitoring and alerting.

**In Scope:**
- Extract existing inline metrics configuration from `ConfigureOpenTelemetry` into a dedicated extension method `ConfigureMetricsOpenTelemetry` in `Extensions.cs`
- Register ASP.NET Core instrumentation for web request metrics (request rates, durations, active requests)
- Add HttpClient instrumentation for outbound call metrics
- Add .NET runtime instrumentation for process-level metrics (memory, GC, CPU, thread pool)
- Ensure the OTLP exporter is conditionally added based on the presence of `OTEL_EXPORTER_OTLP_ENDPOINT` configuration
- Update `ConfigureOpenTelemetry` to delegate metrics setup to the new method

**Out of Scope:**
- Logging setup (covered by PH2-T01)
- Tracing setup (covered by PH2-T02)
- Health check registration (covered by PH2-T05)
- API project changes for consuming the extension method
- Custom application metrics (future enhancement)

## Implementation Steps

### Phase 1: Package Dependencies

- Step 1. Verify that `OpenTelemetry.Exporter.OpenTelemetryProtocol` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Exporter.OpenTelemetryProtocol`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 2. Verify that `OpenTelemetry.Extensions.Hosting` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Extensions.Hosting`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 3. Verify that `OpenTelemetry.Instrumentation.AspNetCore` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Instrumentation.AspNetCore`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 4. Verify that `OpenTelemetry.Instrumentation.Http` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Instrumentation.Http`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 5. Verify that `OpenTelemetry.Instrumentation.Runtime` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Instrumentation.Runtime`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Metrics Extension Method

- Step 6. In `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, create a new public extension method `ConfigureMetricsOpenTelemetry<TBuilder>` where `TBuilder : IHostApplicationBuilder`. This method calls `builder.Services.AddOpenTelemetry().WithMetrics()` and configures the metrics pipeline following [best practices](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel).
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 7. Inside the new `ConfigureMetricsOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `.AddAspNetCoreInstrumentation()` to capture ASP.NET Core web request metrics including request rates, response time histograms, and active request counts.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 8. Inside the new `ConfigureMetricsOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `.AddHttpClientInstrumentation()` to capture metrics for outbound HTTP calls made by the API (request duration, active requests, etc.).
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 9. Inside the new `ConfigureMetricsOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `.AddRuntimeInstrumentation()` to capture .NET runtime metrics including memory usage, GC collections, CPU time, thread pool queue length, and process-level counters.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 3: Integration with Existing ConfigureOpenTelemetry

- Step 10. Update the existing `ConfigureOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs` to call `Builder.ConfigureMetricsOpenTelemetry()` and remove the inline `.WithMetrics(...)` block (lines 46-51). This ensures metrics setup is delegated to the new dedicated method while preserving backward compatibility for callers of `ConfigureOpenTelemetry`.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 4: Build Verification

- Step 11. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm zero compilation errors.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm the project compiles with zero errors and zero warnings treated as errors.
- Verification Step 2. Inspect `SimpleTicketSystem.ServiceDefaults/Extensions.cs` and confirm that: (a) a public method named `ConfigureMetricsOpenTelemetry` exists, (b) it calls `.WithMetrics()` with `AddAspNetCoreInstrumentation()`, `AddHttpClientInstrumentation()`, and `AddRuntimeInstrumentation()`, and (c) the OTLP exporter is added conditionally based on `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Verification Step 3. Start the Api project via AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` with the Aspire Dashboard running, and confirm that metrics for ASP.NET Core requests, HttpClient calls, and .NET runtime (memory, GC) appear in the Dashboard's Metrics view within 30 seconds of making a request to any endpoint.

## Depends On
PH2-T02 (Add OpenTelemetry Tracing Setup — tracing must be extracted first so we can cleanly refactor `ConfigureOpenTelemetry` without disrupting it)

## References
- [Microsoft: .NET observability with OpenTelemetry](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel) - Official guide for configuring OpenTelemetry in ASP.NET Core applications.
- [Aspire: C# Service Defaults](https://aspire.dev/fundamentals/c-service-defaults) - Documentation on the Aspire ServiceDefaults project template and its extension methods.
- [OpenTelemetry OTLP Exporter Configuration](https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Exporter.OpenTelemetryProtocol#exporter-configuration) - Environment variable reference for configuring the OTLP exporter endpoint, protocol, and headers.
- [.NET Runtime Instrumentation](https://www.nuget.org/packages/OpenTelemetry.Instrumentation.Runtime) - Package providing automatic metrics for .NET runtime internals (memory, GC, CPU, thread pool).
- Consideration: The existing `Extensions.cs` already has a combined `ConfigureOpenTelemetry` method that handles logging, metrics, and tracing together. This ticket refactors to extract metrics into its own method while keeping backward compatibility via delegation from `ConfigureOpenTelemetry`.
- Consideration: Runtime instrumentation (`AddRuntimeInstrumentation`) provides valuable process-level health indicators (memory pressure, GC frequency) without any code changes in the application layer. These are essential for detecting memory leaks and performance degradation early.
- Evaluation: Using the Aspire ServiceDefaults pattern (shared library with extension methods) rather than configuring telemetry directly in each project's Program.cs ensures consistency across all services and reduces code duplication.

## Technology
C#, .NET 10, OpenTelemetry, OTLP Exporter, ASP.NET Core Metrics, Runtime Instrumentation, Azure Aspire
