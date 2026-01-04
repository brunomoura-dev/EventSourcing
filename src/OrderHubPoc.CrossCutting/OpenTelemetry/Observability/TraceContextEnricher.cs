using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Serilog.Core;
using Serilog.Events;

namespace ProcessarTrackingLojaFisica.Worker.OpenTelemetry.Observability;

[ExcludeFromCodeCoverage]
public class TraceContextEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var activity = Activity.Current;

        if (activity == null) return;
        
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("TraceId", () => activity.TraceId.ToString()));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("SpanId", () => activity.SpanId.ToString()));
        if (activity.ParentSpanId != default)
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("ParentId", activity.ParentSpanId.ToString()));
    }
}