using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;

public delegate void TimerSupportHandler(long e);

[ExcludeFromCodeCoverage]
public class TimerSupport : IDisposable
{
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private bool _disposed;
    public event TimerSupportHandler? TimerSupportHandler;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            _stopwatch.Stop();
            TimerSupportHandler?.Invoke(_stopwatch.ElapsedMilliseconds);
        }
        _disposed = true;
    }

}