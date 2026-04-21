using OrderHubPoc.CrossCutting.OpenTelemetry.Observability;
using OrderHubPoc.EventConsumer.Extensions;
using OrderHubPoc.Ioc.Extensions;
using Reactive.Kafka.Extensions;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddEnvironmentVariables();
builder.ConfigurePostgres();
builder.ConfigureKafka();
builder.ConfigureMongoDb();
builder.ConfigureMediator();
builder.ConfigureServicesApplication();
builder.ConfigureObservability(config =>
{
    config.ServiceName = "order-hub-consumer";
    config.Namespace = "OrderHubPoc.*";
    config.MeterFactoryName = "OrderHubPoc";
});

var host = builder.Build();
await host.RunConsumersAsync();
await host.RunAsync();