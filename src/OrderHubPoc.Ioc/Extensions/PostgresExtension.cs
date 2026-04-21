using JasperFx;
using JasperFx.Events;
using JasperFx.Events.Daemon;
using JasperFx.Events.Projections;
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
        /// <summary>
        /// Configure PostgreSQL with Marten for Event Sourcing with Async Daemon.
        /// Use this for services that need to process events (e.g., EventConsumer).
        /// </summary>
        public void ConfigurePostgres()
        {
            var connectionString = builder.Configuration.GetConnectionString("PostgresOrderHub")!;
            
            builder.Services.AddNpgsqlDataSource(connectionString);

            builder.Services.AddSingleton<OrderProjection>();
            builder.Services.AddScoped<OrderSnapshotService>(); // Scoped because IDocumentSession is scoped
            
            builder.Services.AddMarten(sp =>
                {
                    var options = new StoreOptions();
                    options.Connection(connectionString);
                    options.DatabaseSchemaName = "order_hub";
                    options.Events.MetadataConfig.HeadersEnabled = true;
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.Events.StreamIdentity = StreamIdentity.AsString;
                    options.Events.AddEventType<OrderCommand>();
                    
                    var projection = sp.GetRequiredService<OrderProjection>();
                    options.Projections.Add(projection, ProjectionLifecycle.Async);
                    
                    return options;
                })
                .AddAsyncDaemon(DaemonMode.Solo)
                .UseLightweightSessions()
                .UseNpgsqlDataSource();
        }

        /// <summary>
        /// Configure PostgreSQL with Marten for Event Sourcing WITHOUT Async Daemon.
        /// Use this for services that only query data (e.g., API).
        /// This avoids unnecessary polling queries to the database.
        /// </summary>
        public void ConfigurePostgresReadOnly()
        {
            var connectionString = builder.Configuration.GetConnectionString("PostgresOrderHub")!;
            
            builder.Services.AddNpgsqlDataSource(connectionString);

            builder.Services.AddSingleton<OrderProjection>();
            builder.Services.AddScoped<OrderSnapshotService>(); // Scoped because IDocumentSession is scoped
            
            builder.Services.AddMarten(sp =>
                {
                    var options = new StoreOptions();
                    options.Connection(connectionString);
                    options.DatabaseSchemaName = "order_hub";
                    options.Events.MetadataConfig.HeadersEnabled = true;
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.Events.StreamIdentity = StreamIdentity.AsString;
                    options.Events.AddEventType<OrderCommand>();
                    
                    var projection = sp.GetRequiredService<OrderProjection>();
                    options.Projections.Add(projection, ProjectionLifecycle.Async);
                    
                    return options;
                })
                // No AddAsyncDaemon() - API only reads data, no need for background polling
                .UseLightweightSessions()
                .UseNpgsqlDataSource();
        }
    }
}