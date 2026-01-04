using JasperFx;
using JasperFx.Events;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderHubPoc.Application.Handlers.Order;

namespace OrderHubPoc.Ioc.Extensions;

public static class PostgresExtension
{
    extension(IHostApplicationBuilder builder)
    {
        public void ConfigurePostgres()
        {
            var connectionString = builder.Configuration.GetConnectionString("PostgresOrderHub")!;
            
            builder.Services.AddNpgsqlDataSource(connectionString);
            builder.Services.AddMarten(options =>
                {
                    options.Connection(connectionString);
                    options.DatabaseSchemaName = "order_hub";
                    options.Events.MetadataConfig.HeadersEnabled = true;
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.Events.StreamIdentity = StreamIdentity.AsString;
                    options.Events.AddEventType<OrderCommand>();
                })
                .UseLightweightSessions()
                .UseNpgsqlDataSource();
        }
    }
}