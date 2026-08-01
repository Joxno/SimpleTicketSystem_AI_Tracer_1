using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ServiceDiscovery;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Microsoft.EntityFrameworkCore;
namespace Microsoft.Extensions.Hosting;

public static class Extensions
{
    internal const string HEALTH_ENDPOINT_PATH = "/health";
    internal const string ALIVENESS_ENDPOINT_PATH = "/alive";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder Builder)
        where TBuilder : IHostApplicationBuilder
    {
        Builder.ConfigureOpenTelemetry();

        Builder.AddDefaultHealthChecks();

        Builder.Services.AddServiceDiscovery();

        Builder.Services.ConfigureHttpClientDefaults(Http =>
        {
            Http.AddStandardResilienceHandler();
            Http.AddServiceDiscovery();
        });

        return Builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder Builder)
        where TBuilder : IHostApplicationBuilder
    {
        Builder.Logging.AddOpenTelemetry(Logging =>
        {
            Logging.IncludeFormattedMessage = true;
            Logging.IncludeScopes = true;
        });

        Builder.Services.AddOpenTelemetry()
            .WithMetrics(Metrics =>
            {
                Metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
            })
            .WithTracing(Tracing =>
            {
                Tracing.AddSource(Builder.Environment.ApplicationName)
                    .AddAspNetCoreInstrumentation(T =>
                        T.Filter = Context =>
                            !Context.Request.Path.StartsWithSegments(HEALTH_ENDPOINT_PATH, StringComparison.OrdinalIgnoreCase)
                            && !Context.Request.Path.StartsWithSegments(ALIVENESS_ENDPOINT_PATH, StringComparison.OrdinalIgnoreCase)
                    )
                    .AddHttpClientInstrumentation();
            });

        _AddOpenTelemetryExporters(Builder);

        return Builder;
    }

    public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder Builder)
        where TBuilder : IHostApplicationBuilder
    {
        Builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return Builder;
    }

    public static TBuilder AddEfCoreHealthCheck<TBuilder, TContext>(this TBuilder Builder)
        where TBuilder : IHostApplicationBuilder
        where TContext : DbContext
    {
        Builder.Services.AddHealthChecks().AddDbContextCheck<TContext>();

        return Builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication App)
    {
        if (App.Environment.IsDevelopment())
        {
            App.MapHealthChecks(HEALTH_ENDPOINT_PATH);
            App.MapHealthChecks(ALIVENESS_ENDPOINT_PATH, new HealthCheckOptions
            {
                Predicate = R => R.Tags.Contains("live")
            });
        }

        return App;
    }

    private static void _AddOpenTelemetryExporters<TBuilder>(TBuilder Builder)
        where TBuilder : IHostApplicationBuilder
    {
        bool t_UseOtlpExporter = !string.IsNullOrWhiteSpace(Builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        if (t_UseOtlpExporter)
        {
            Builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }
    }
}
