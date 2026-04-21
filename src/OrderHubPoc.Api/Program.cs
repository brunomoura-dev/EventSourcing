using HotChocolate.Diagnostics;
using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Application.Handlers.Order;
using OrderHubPoc.Application.Handlers.Payment.Request;
using OrderHubPoc.CrossCutting.OpenTelemetry.Observability;
using OrderHubPoc.CrossCutting.Options;
using OrderHubPoc.Ioc.Extensions;
using OrderHubPoc.Api.GraphQL;
using OrderHubPoc.Api.GraphQL.Types;
using OrderHubPoc.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configure services
var kafkaSettingsSection = builder.Configuration.GetRequiredSection("Kafka");
var kafkaSettings = kafkaSettingsSection.Get<KafkaOption>();
if (kafkaSettings is null)
    throw new InvalidOperationException("Kafka settings cannot be null");
builder.Services.Configure<KafkaOption>(kafkaSettingsSection);

builder.ConfigureKafkaProducerDefaults();
builder.ConfigureMediator();
builder.ConfigurePostgresReadOnly(); // Use read-only config without Async Daemon
builder.ConfigureServicesApplication();
builder.ConfigureMongoDb();

// Configure OpenTelemetry observability
builder.ConfigureObservability(config =>
{
    config.ServiceName = "order-hub-api";
    config.Namespace = "OrderHubPoc.*";
    config.MeterFactoryName = "OrderHubPoc";
    config.UnwantedRoute = ["/healthy", "/metrics", "/alive", "/swagger", "/favicon.ico"];
    config.MetricOptions.Port = 9097; // Use different port than EventConsumer (9096)
});

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add GraphQL with instrumentation
builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddType<OrderType>()
    .AddFiltering()
    .AddSorting()
    .AddProjections()
    .ModifyPagingOptions(opt =>
    {
        opt.DefaultPageSize = 10;
        opt.MaxPageSize = 50;
        opt.IncludeTotalCount = true;
    })
    .AddInstrumentation(o =>
    {
        o.IncludeDocument = true;
        o.IncludeDataLoaderKeys = true;
        o.RequestDetails = RequestDetails.All;
        o.RenameRootActivity = true;
        o.Scopes = ActivityScopes.All;
    });

var app = builder.Build();

// Configure swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Add GraphQL trace enricher middleware (must be before MapGraphQL)
app.UseGraphQlTraceEnricher();

// Map GraphQL endpoint
app.MapGraphQL("/graphql");

// Endpoint to test OrderCommand
app.MapPost("/api/orders", async (OrderCommand command, IMediator mediator, CancellationToken ct) =>
{
    var orderId = await mediator.Send(command, ct);
    return Results.Ok(new { OrderId = orderId, Message = "Order event created successfully" });
})
.WithName("CreateOrderEvent")
.WithTags("Orders");

// Endpoint to test PaymentCommand
app.MapPost("/api/payments", async (PaymentCommand command, IMediator mediator, CancellationToken ct) =>
{
    var orderId = await mediator.Send(command, ct);
    return Results.Ok(new { OrderId = orderId, Message = "Payment event created successfully" });
})
.WithName("CreatePaymentEvent")
.WithTags("Payments");

app.MapGet("/", () => "OrderHub API - Use /swagger for REST API or /graphql for GraphQL");

app.Run();

