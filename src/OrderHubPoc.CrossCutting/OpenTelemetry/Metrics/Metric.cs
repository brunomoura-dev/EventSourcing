using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Metrics;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;

[ExcludeFromCodeCoverage]
public class Metric : IMetric
{
    private readonly Counter<int> _exceptionCount;
    private readonly Histogram<double> _processDuration;
    private readonly Counter<int> _validationErrorCount;

    public Metric(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("OrderHubPoc");
        _processDuration = meter.CreateHistogram<double>(MetricName.ProcessDuration.Name, null, MetricName.ProcessDuration.Description);
        _exceptionCount = meter.CreateCounter<int>(MetricName.ExceptionCount.Name, null, MetricName.ExceptionCount.Description);
        _validationErrorCount = meter.CreateCounter<int>(MetricName.ValidationErrorCount.Name, null, MetricName.ValidationErrorCount.Description);
    }
    
    public void AddValidationErrorCount(string alias, int i = 1) => _validationErrorCount.Add(i, SetAlias(alias));
    public void AddExceptionCount(Exception ex)
    {
        var alias = ex.GetType().Name;
        _exceptionCount.Add(1, SetAlias(alias));
    }

    public IDisposable AddProcessDuration(string alias)
    {
        var timer = new TimerSupport();
        timer.TimerSupportHandler += e => { _processDuration.Record(e, SetAlias(alias)); };
        return timer;
    }

    private static TagList SetAlias(string value) => new() { { "alias", value } };
}