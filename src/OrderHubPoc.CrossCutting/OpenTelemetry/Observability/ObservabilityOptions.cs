using System.Diagnostics.CodeAnalysis;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Formatting;
using Serilog.Templates;

namespace ProcessarTrackingLojaFisica.Worker.OpenTelemetry.Observability;

[ExcludeFromCodeCoverage]
public class ObservabilityOptions
{
    public string ServiceName { get; set; } = null!;
    public string MeterFactoryName { get; set; } = "Frpe";
    public string Namespace { get; set; } = "FRPE.*";
    public string? DefaultScrapeEndpointPath { get; set; } = "/metrics";
    public string MetricInstrumentName { get; set; } = "frpe_process_duration";

    public MetricOptions MetricOptions { get; set; } = new();
    
    public IList<string> UnwantedRoute { get; set; } = ["/healthy", "/metrics", "/alive", "/swagger"];

    public ITextFormatter LogExpressionTemplate { get; set; } =
        new ExpressionTemplate("{ {Timestamp: @t, Level: @l, Message: @m, Exception: @x, ..@p} }\n");
}

[ExcludeFromCodeCoverage]
public record MetricOptions
{
    public string Host { get; set; } = "*";
    public uint Port { get; set; } = 9096;
    public string Protocol { get; set; } = "http";
}