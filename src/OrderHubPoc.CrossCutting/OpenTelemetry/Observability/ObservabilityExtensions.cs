using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;
using OrderHubPoc.CrossCutting.OpenTelemetry.Processors;
using ProcessarTrackingLojaFisica.Worker.OpenTelemetry.Observability;
using Reactive.Kafka.Extensions;
using Reactive.Kafka.Extensions.OpenTelemetry;
using Serilog;
using Serilog.Exceptions;
using Serilog.Exceptions.Core;
using Serilog.Filters;
using Metric = OrderHubPoc.CrossCutting.OpenTelemetry.Metrics.Metric;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Observability;

[ExcludeFromCodeCoverage]
public static class ObservabilityExtensions
{
    private static MetricStreamConfiguration MetricStreamConfiguration => new ExplicitBucketHistogramConfiguration
    {
        Boundaries = [0.01, 0.02, 0.05, 0.1, 0.25, 0.5, 1, 1.5, 2, 5, 10, 30]
    };

    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        
        public void ConfigureObservability(Action<ObservabilityOptions> configure )
        {
            builder.Services.AddSingleton<IMetric, Metric>();
            ArgumentNullException.ThrowIfNull(configure);
        
            var options = new ObservabilityOptions();
            configure.Invoke(options);
        
            builder.ConfigureObservability(options);
        }

        public void ConfigureObservability(ObservabilityOptions options)
        {
            ArgumentException.ThrowIfNullOrEmpty(options.ServiceName);
            ArgumentNullException.ThrowIfNull(options.UnwantedRoute);
        
            builder.ConfigureOpenTelemetryLogging(options);
            builder.ConfigureOpenTelemetry(options);
            builder.Services.AddSingleton<IStartupFilter>(new ObservabilityStartupFilter(options));
        }

        public void ConfigureOpenTelemetryLogging(ObservabilityOptions options )
        {
            var logExclusionPredicate = Matching.WithProperty<string>("RequestPath", p => options.UnwantedRoute.Any(p.StartsWith));
            var logConfiguration = new LoggerConfiguration()
                .ReadFrom.Configuration(builder.Configuration)
                .Filter.ByExcluding(logExclusionPredicate)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", options.ServiceName)
                .Enrich.WithActivityTags()
                .Enrich.WithActivityParentId()
                .Enrich.With<TraceContextEnricher>()
                .Enrich.WithEnvironmentName()
                .Enrich.WithEnvironmentUserName()
                .Enrich.WithThreadName()
                .Enrich.WithProcessName()
                .Enrich.WithMachineName()
                .Enrich.WithThreadId()
                .Enrich.WithProcessId()
                .Enrich.WithClientIp()
                .Enrich.WithCorrelationId()
                .Enrich.WithCorrelationIdHeader()
                .Enrich.WithExceptionDetails(new DestructuringOptionsBuilder().WithDefaultDestructurers())
                .WriteTo.Console(options.LogExpressionTemplate);
        
            Log.Logger = logConfiguration.CreateLogger();
            builder.Services.AddSerilog(Log.Logger, dispose: true);
            builder.Services.AddHttpLogging(logging =>
            {
                logging.LoggingFields = HttpLoggingFields.All;
                logging.RequestHeaders.Add(HeaderNames.ContentType);
                logging.RequestHeaders.Add(HeaderNames.ContentEncoding);
                logging.MediaTypeOptions.AddText("application/json");
                logging.MediaTypeOptions.AddText("multipart/form-data");
                logging.RequestBodyLogLimit = 4096;
                logging.ResponseBodyLogLimit = 4096;
            });
            builder.Services.AddLogging(logging =>
            {
                logging.AddOpenTelemetry(lb =>
                {
                    lb.IncludeFormattedMessage = true;
                    lb.IncludeScopes = true;
                    if (HasOtelExporter(builder.Configuration))
                        lb.AddOtlpExporter();
                
                }).Configure(openTelemetryLoggerOptions => openTelemetryLoggerOptions.ActivityTrackingOptions =
                    ActivityTrackingOptions.TraceId
                    | ActivityTrackingOptions.SpanId
                    | ActivityTrackingOptions.ParentId
                    | ActivityTrackingOptions.TraceState
                );
            });
        }

        private void ConfigureOpenTelemetry(ObservabilityOptions options)
        {
            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(options.ServiceName))
                .WithMetrics(metrics =>
                {
                    metrics
                        .AddMeter(
                            options.ServiceName,
                            options.MeterFactoryName,
                            "Microsoft.AspNetCore.Hosting",
                            "Microsoft.AspNetCore.Server.Kestrel",
                            "System.Net.Http",
                            $"{options.Namespace}"
                        )
                        .AddRuntimeInstrumentation()
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddProcessInstrumentation()
                        .AddReactiveKafkaInstrumentation()
                        .AddView(
                            instrumentName: options.MetricInstrumentName,
                            MetricStreamConfiguration
                        );
              
                    metrics.AddPrometheusHttpListener(opt => opt.UriPrefixes =
                            [$"{options.MetricOptions.Protocol}://{options.MetricOptions.Host}:{options.MetricOptions.Port}/"])
                        .AddPrometheusExporter();
                
                    if (HasOtelExporter(builder.Configuration))
                        metrics.AddOtlpExporter((_, readerOptions) 
                            => readerOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 10000);
                })
            
                .WithTracing(tracing =>
                {
                    tracing
                        .ConfigureResource(resource => resource.AddService(options.ServiceName))
                        .AddSource($"{options.Namespace}")
                        .AddReactiveKafkaInstrumentation()
                        .AddSource("MongoDB.Driver.Core.Extensions.DiagnosticSources")
                        .AddSource("MongoDB.Driver")
                        .AddSource("Microsoft.Data.SqlClient")
                        .AddSource("Npgsql")
                        .AddSource("HotChocolate.Execution")
                        .AddSource("HotChocolate.AspNetCore")
                        .AddSource("GreenDonut")
                        .AddHttpClientInstrumentation()
                        .AddProcessor(new MongoDbEnrichingProcessor())
                        .AddProcessor(new PostgresEnrichingProcessor())
                        .AddAspNetCoreInstrumentation(x =>
                        {
                            x.RecordException = true;
                            x.Filter = ctx =>
                                ctx.Request.Path.HasValue && !options.UnwantedRoute.Any(ctx.Request.Path.Value.StartsWith);
                        })
                        .AddSqlClientInstrumentation(x =>
                        {
                            x.RecordException = true;
                            x.SetDbStatementForText = true;
                        });
                    if (HasOtelExporter(builder.Configuration))
                        tracing.AddOtlpExporter();
                });
        
        }
    }

    private static bool HasOtelExporter(IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            return true;

        return !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT"));
    }
}