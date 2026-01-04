namespace OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;

public interface IMetric
{
    void AddExceptionCount(Exception ex);
    void AddValidationErrorCount(string alias, int i = 1);
    IDisposable AddProcessDuration(string alias);
}