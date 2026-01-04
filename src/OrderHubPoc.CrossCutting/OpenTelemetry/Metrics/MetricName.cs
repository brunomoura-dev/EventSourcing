using System.Diagnostics.CodeAnalysis;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;

[ExcludeFromCodeCoverage]
internal abstract class MetricName
{
    public static readonly (string Name, string Description) ProcessDuration = new("frpe_process_duration", "Process duration");
    public static readonly (string Name, string Description) ExceptionCount = new("frpe_exception", "Exception by system");
    public static readonly (string Name, string Description) ValidationErrorCount = new("frpe_validation_error", "App validation error count");
}