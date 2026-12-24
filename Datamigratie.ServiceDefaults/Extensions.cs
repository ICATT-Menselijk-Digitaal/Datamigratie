using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ServiceDiscovery;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

// Adds common .NET Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
// This project should be referenced by each service project in your solution.
// To learn more about using this project, see https://aka.ms/dotnet/aspire/service-defaults
public static class Extensions
{
    private const string HealthEndpointPath = "/health";
    private const string AlivenessEndpointPath = "/alive";
    private const string DatamigratieMeterName = "Datamigratie.Server";

    // Retries, timeouts and circuit breaker events of the resilience handlers on the http clients
    private const string PollyMeterName = "Polly";

    // The metrics exported to Application Insights: our own, the http client calls (duration per host and status code,
    // time waiting for a connection), the resilience events and the runtime (cpu, memory, gc, thread pool)
    private static readonly HashSet<string> ApplicationInsightsMeterNames =
    [
        DatamigratieMeterName,
        PollyMeterName,
        "System.Net.Http",
        "System.Runtime",
        "OpenTelemetry.Instrumentation.Runtime",
    ];

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();

        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            // Turn on resilience by default
            http.AddStandardResilienceHandler(options =>
            {
                // Configure timeouts based on total attempts (initial attempt + retries)
                // to ensure retries have a chance to succeed within the total request timeout
                // and circuit breaker sampling duration.
                var retryAttempts = options.Retry.MaxRetryAttempts;
                var configuredRequestTimeoutSeconds = builder.Configuration.GetValue<int?>("Migration:RequestTimeoutSeconds") ?? 30;
                var requestTimeoutSeconds = Math.Max(1, configuredRequestTimeoutSeconds);
                var requestTimeout = TimeSpan.FromSeconds(requestTimeoutSeconds);
                var totalAttempts = Math.Max(1, retryAttempts + 1);
                var totalTimeout = TimeSpan.FromSeconds(requestTimeout.TotalSeconds * totalAttempts);
                options.AttemptTimeout.Timeout = requestTimeout;
                options.TotalRequestTimeout.Timeout = totalTimeout;
                options.CircuitBreaker.SamplingDuration = totalTimeout;
            });

            // Turn on service discovery by default
            http.AddServiceDiscovery();
        });

        // Uncomment the following to restrict the allowed schemes for service discovery.
        // builder.Services.Configure<ServiceDiscoveryOptions>(options =>
        // {
        //     options.AllowedSchemes = ["https"];
        // });

        return builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource =>
            {
                // Aspire sets OTEL_SERVICE_NAME locally; elsewhere name the service ourselves, so App Insights
                // shows it as the cloud role instead of unknown_service (the instance id tells the pods apart)
                if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_SERVICE_NAME"]))
                {
                    resource.AddService(builder.Environment.ApplicationName);
                }

                resource.AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName)]);
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(PollyMeterName)
                    .AddMeter(DatamigratieMeterName);
            })
            .WithTracing(tracing =>
            {
                tracing.AddSource(builder.Environment.ApplicationName)
                    .AddAspNetCoreInstrumentation(tracing =>
                        // Exclude health check requests from tracing
                        tracing.Filter = context =>
                            !context.Request.Path.StartsWithSegments(HealthEndpointPath)
                            && !context.Request.Path.StartsWithSegments(AlivenessEndpointPath)
                    )
                    // Uncomment the following line to enable gRPC instrumentation (requires the OpenTelemetry.Instrumentation.GrpcNetClient package)
                    //.AddGrpcClientInstrumentation()
                    .AddHttpClientInstrumentation();
            });

        builder.AddOpenTelemetryExporters();

        return builder;
    }

    private static TBuilder AddOpenTelemetryExporters<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        var useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        if (useOtlpExporter)
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }

        var applicationInsightsConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];

        if (!string.IsNullOrWhiteSpace(applicationInsightsConnectionString))
        {
            // Traces and the metrics needed for performance research go to Application Insights.
            // Logs and the remaining metrics (ASP.NET Core, Kestrel, DNS) are left out to keep ingestion, and so the costs, small.
            builder.Services.AddOpenTelemetry()
                .WithMetrics(metrics => metrics
                    .AddView(instrument => ApplicationInsightsMeterNames.Contains(instrument.Meter.Name) ? null : MetricStreamConfiguration.Drop)
                    .AddAzureMonitorMetricExporter(options => options.ConnectionString = applicationInsightsConnectionString))
                .WithTracing(tracing => tracing
                    .AddAzureMonitorTraceExporter(options => options.ConnectionString = applicationInsightsConnectionString));
        }

        return builder;
    }

    public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddHealthChecks()
            // Add a default liveness check to ensure app is responsive
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // All health checks must pass for app to be considered ready to accept traffic after starting
        app.MapHealthChecks(HealthEndpointPath).AllowAnonymous();

        // Only health checks tagged with the "live" tag must pass for app to be considered alive
        app.MapHealthChecks(AlivenessEndpointPath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("live")
        }).AllowAnonymous();

        return app;
    }
}
