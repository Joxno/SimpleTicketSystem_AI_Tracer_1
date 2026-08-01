# Add OpenTelemetry Logging Setup

## Ticket ID
PH2-T01

## Ticket Title
Add OpenTelemetry Logging Setup to ServiceDefaults Shared Library

## Description & Scope

Create an extension method in the `SimpleTicketSystem.ServiceDefaults` project that configures OpenTelemetry logging export for ASP.NET Core applications. This establishes the foundation for structured log collection, enabling logs from all services (Api, Frontend) to flow through the OTLP protocol into the Aspire Dashboard.

**In Scope:**
- Add required NuGet packages for OpenTelemetry logging if not already present in `SimpleTicketSystem.ServiceDefaults.csproj`
- Create a dedicated extension method `ConfigureLoggingOpenTelemetry` in `Extensions.cs` that configures `ILogger` with OTLP export, including formatted messages and scopes
- Ensure the OTLP exporter is conditionally added based on the presence of `OTEL_EXPORTER_OTLP_ENDPOINT` configuration

**Out of Scope:**
- Tracing setup (covered by PH2-T02)
- Metrics setup (covered by PH2-T03)
- Health check registration (covered by PH2-T05)
- API project changes for consuming the extension method

## Implementation Steps

### Phase 1: Package Dependencies

- Step 1. Verify that `OpenTelemetry.Exporter.OpenTelemetryProtocol` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Exporter.OpenTelemetryProtocol`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

- Step 2. Verify that `OpenTelemetry.Extensions.Hosting` is referenced in `SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj`. If missing, add it using `dotnet add SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj package OpenTelemetry.Extensions.Hosting`.
- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Logging Extension Method

- Step 3. In `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, create a new public extension method `ConfigureLoggingOpenTelemetry<TBuilder>` where `TBuilder : IHostApplicationBuilder`. This method configures `builder.Logging.AddOpenTelemetry()` with `IncludeFormattedMessage = true` and `IncludeScopes = true` following [best practices](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel).
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 4. Inside the new `ConfigureLoggingOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs`, add a call to `_AddLoggingOtlpExporter(Builder)` that checks for the `OTEL_EXPORTER_OTLP_ENDPOINT` configuration key and conditionally adds the OTLP exporter via `builder.Services.Configure<OpenTelemetryLoggerOptions>(logging => logging.AddOtlpExporter())`.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

- Step 5. Add a new private helper method `_AddLoggingOtlpExporter<TBuilder>` in `SimpleTicketSystem.ServiceDefaults/Extensions.cs` that reads `builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]` and adds the OTLP exporter only when the value is non-null and non-empty, following the Aspire Service Defaults pattern.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 3: Integration with Existing ConfigureOpenTelemetry

- Step 6. Update the existing `ConfigureOpenTelemetry` method in `SimpleTicketSystem.ServiceDefaults/Extensions.cs` to call `Builder.ConfigureLoggingOpenTelemetry()` at the start, replacing the inline `builder.Logging.AddOpenTelemetry(...)` block. This ensures logging setup is delegated to the new dedicated method while preserving backward compatibility for callers of `ConfigureOpenTelemetry`.
- Relevant Skills: best-practices-aspnet-core-telemetry, csharp-code-style

### Phase 4: Build Verification

- Step 7. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm zero compilation errors.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.ServiceDefaults/SimpleTicketSystem.ServiceDefaults.csproj` and confirm the project compiles with zero errors and zero warnings treated as errors.
- Verification Step 2. Inspect `SimpleTicketSystem.ServiceDefaults/Extensions.cs` and confirm that: (a) a public method named `ConfigureLoggingOpenTelemetry` exists, (b) it calls `builder.Logging.AddOpenTelemetry()` with both `IncludeFormattedMessage = true` and `IncludeScopes = true`, and (c) the OTLP exporter is added conditionally based on `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Verification Step 3. Start the Api project via AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` with the Aspire Dashboard running, and confirm that log entries from the API appear in the Dashboard's Logs view within 30 seconds of making a request to any endpoint.

## Depends On
PH1-T06 (Configure Aspire References — AppHost must be set up so the Api project can run with OTLP telemetry flowing to the dashboard)

## References
- [Microsoft: .NET observability with OpenTelemetry](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel) - Official guide for configuring OpenTelemetry in ASP.NET Core applications.
- [Aspire: C# Service Defaults](https://aspire.dev/fundamentals/c-service-defaults) - Documentation on the Aspire ServiceDefaults project template and its extension methods.
- [OpenTelemetry OTLP Exporter Configuration](https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Exporter.OpenTelemetryProtocol#exporter-configuration) - Environment variable reference for configuring the OTLP exporter endpoint, protocol, and headers.
- Consideration: The existing `Extensions.cs` already has a combined `ConfigureOpenTelemetry` method that handles logging, metrics, and tracing together. This ticket refactors to extract logging into its own method while keeping backward compatibility via delegation from `ConfigureOpenTelemetry`.
- Evaluation: Using the Aspire ServiceDefaults pattern (shared library with extension methods) rather than configuring telemetry directly in each project's Program.cs ensures consistency across all services and reduces code duplication.

## Technology
C#, .NET 10, OpenTelemetry, OTLP Exporter, ASP.NET Core Logging, Azure Aspire
