using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Serilog;

namespace ProcessarTrackingLojaFisica.Worker.OpenTelemetry.Observability;

[ExcludeFromCodeCoverage]
public class ObservabilityStartupFilter(ObservabilityOptions options) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseSerilogRequestLogging();

            if (!string.IsNullOrWhiteSpace(options.DefaultScrapeEndpointPath))
            {
                app.UseRouting();
                app.UseOpenTelemetryPrometheusScrapingEndpoint(options.DefaultScrapeEndpointPath);
            }

            next(app);
        };
    }
}