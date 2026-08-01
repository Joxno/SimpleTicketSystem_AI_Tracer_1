# Add OpenTelemetry Tracing Setup

## Ticket ID
PH2-T02

## Ticket Title
Add OpenTelemetry Tracing Setup to ServiceDefaults Shared Library

## Description & Scope

Create an extension method in the `SimpleTicketSystem.ServiceDefaults` project that configures OpenTelemetry tracing export with activity source registration. This enables distributed trace collection for all HTTP requests flowing through the API, allowing traces to appear in the Aspire Dashboard for debugging and performance analysis.

**In Scope:**
- Extract existing inline tracing configuration from `ConfigureOpenTelemetry` into a dedicated extension method `ConfigureTracingOpenTelemetry` in `Extensions.cs`
- Register the application's `ActivitySource` using the environment's application name
- Add ASP.NET Core instrumentation with filtering to exclude health check and aliveness endpoint traces
- Add HttpClient instrumentation for outbound call tracing
- Ensure the OTLP exporter is conditionally added based on the presence of `OTEL_EXPORTER_OTLP_ENDPOINT` configuration
- Update `ConfigureOpenTelemetry` to delegate tracing setup to the new method

**Out of Scope:**
- Logging setup (covered by PH2-T01)
- Metrics setup (covered by PH2-T03)
- Health check registration (covered by PH2-T05)
- API project changes for consuming the extension method

## Implementation Steps

### Phase 1: Package Dependencies

- Step 1. Verify that `OpenTelemetry.Exporter.OpenTelemetryProtocol` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Exporter.OpenTelemetryProtocol`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 2. Verify that `OpenTelemetry.Extensions.Hosting` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Extensions.Hosting`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Tracing Extension Method

- Step 3. In `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, create a new public extension method `ConfigureTracingOpenTelemetry<TBuilder>` where `TBuilder : IHostApplicationBuilder`. This method calls `builder.Services.AddOpenTelemetry().WithTracing()` and configures the tracing pipeline following [best practices](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel).
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 4. Inside the new `ConfigureTracingOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `Tracing.AddSource(Builder.Environment.ApplicationName)` to register the application's ActivitySource so that custom traces emitted by the API are captured by OpenTelemetry.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 5. Inside the new `ConfigureTracingOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `.AddAspNetCoreInstrumentation()` with a filter that excludes traces for health check and aliveness endpoints using `T.Filter = Context => !Context.Request.Path.StartsWithSegments(HEALTH_ENDPOINT_PATH, StringComparison.OrdinalIgnoreCase) && !Context.Request.Path.StartsWithSegments(ALIVENESS_ENDPOINT_PATH, StringComparison.OrdinalIgnoreCase)` to reduce noise in the trace data.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 6. Inside the new `ConfigureTracingOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add `.AddHttpClientInstrumentation()` to capture traces for outbound HTTP calls made by the API (e.g., calls to external services or databases).
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 3: Integration with Existing ConfigureOpenTelemetry

- Step 7. Update the existing `ConfigureOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs` to call `Builder.ConfigureTracingOpenTelemetry()` and remove the inline `.WithTracing(...)` block (lines 52-61). This ensures tracing setup is delegated to the new dedicated method while preserving backward compatibility for callers of `ConfigureOpenTelemetry`.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 4: Build Verification

- Step 8. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm zero compilation errors.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm the project compiles with zero errors and zero warnings treated as errors.
- Verification Step 2. Inspect `SimpleTicketSystem.ServiceDefaults/Extensions.cs` and confirm that: (a) a public method named `ConfigureTracingOpenTelemetry` exists, (b) it calls `.WithTracing()` with `AddSource(Builder.Environment.ApplicationName)`, `AddAspNetCoreInstrumentation()` with the health check filter, and `AddHttpClientInstrumentation()`, and (c) the OTLP exporter is added conditionally based on `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Verification Step 3. Start the Api project via AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` with the Aspire Dashboard running, and confirm that trace spans for API requests appear in the Dashboard's Traces view within 30 seconds of making a request to any endpoint.

## Depends On
PH2-T01 (Add OpenTelemetry Logging Setup — logging must be extracted first so we can cleanly refactor `ConfigureOpenTelemetry` without disrupting it)

## References
- [Microsoft: .NET observability with OpenTelemetry](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel) - Official guide for configuring OpenTelemetry in ASP.NET Core applications.
- [Aspire: C# Service Defaults](https://aspire.dev/fundamentals/c-service-defaults) - Documentation on the Aspire ServiceDefaults project template and its extension methods.
- [OpenTelemetry OTLP Exporter Configuration](https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Exporter.OpenTelemetryProtocol#exporter-configuration) - Environment variable reference for configuring the OTLP exporter endpoint, protocol, and headers.
- [Collect a distributed trace](https://learn.microsoft.com/dotnet/core/diagnostics/distributed-tracing-collection-walkthroughs) - Walkthrough of collecting traces using OpenTelemetry in ASP.NET Core.
- Consideration: The existing `Extensions.cs` already has a combined `ConfigureOpenTelemetry` method that handles logging, metrics, and tracing together. This ticket refactors to extract tracing into its own method while keeping backward compatibility via delegation from `ConfigureOpenTelemetry`.
- Consideration: Filtering health check and aliveness endpoints from traces is important to prevent trace data pollution, as these endpoints are called frequently by load balancers and orchestrators.
- Evaluation: Using the Aspire ServiceDefaults pattern (shared library with extension methods) rather than configuring telemetry directly in each project's Program.cs ensures consistency across all services and reduces code duplication.

## Technology
C#, .NET 10, OpenTelemetry, OTLP Exporter, ASP.NET Core Tracing, ActivitySource, Azure Aspire
