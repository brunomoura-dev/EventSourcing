using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Application.Handlers.Order;
using OrderHubPoc.Application.Handlers.Payment.Request;
using OrderHubPoc.CrossCutting.Options;
using OrderHubPoc.Ioc.Extensions;
using OrderHubPoc.Api.GraphQL;
using OrderHubPoc.Api.GraphQL.Types;

var builder = WebApplication.CreateBuilder(args);

// Configure services
var kafkaSettingsSection = builder.Configuration.GetRequiredSection("Kafka");
var kafkaSettings = kafkaSettingsSection.Get<KafkaOption>();
if (kafkaSettings is null)
    throw new InvalidOperationException("Kafka settings cannot be null");
builder.Services.Configure<KafkaOption>(kafkaSettingsSection);

builder.ConfigureKafkaProducerDefaults();
builder.ConfigureMediator();
builder.ConfigurePostgres();
builder.ConfigureServicesApplication();
builder.ConfigureMongoDb();

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add GraphQL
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
    });

var app = builder.Build();

// Configure swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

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

