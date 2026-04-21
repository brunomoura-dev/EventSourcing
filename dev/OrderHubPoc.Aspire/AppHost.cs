using OrderHubPoc.Aspire.Extensions;
using Projects;

var builder = DistributedApplication.CreateBuilder(args);

// Kafka 1
var kafka = builder.AddKafka("kafka")
    .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "true")
    .WithEndpoint("tcp", endpoint => endpoint.Port = 9094);

// Kafka 2
var kafka2 = builder.AddKafka("kafka2")
    .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "true")
    .WithEndpoint("tcp", endpoint => endpoint.Port = 9095);

// PostgreSQL
const string usernameParam = "root";
const string passwordParam = "secret";
var connectionStringPostgresOrderHub = $"Host=localhost;Port=5432;Username={usernameParam};Password={passwordParam};Database=order_hub";
var postgres = builder.AddPostgres( name: "postgres-server", port: 5432 )
    .WithEnvironment("POSTGRES_USER", usernameParam)
    .WithEnvironment("POSTGRES_PASSWORD", passwordParam)
    .WithDataVolume()
    .WithBindMount("./PostgresInit", "/docker-entrypoint-initdb.d");

// MongoDB
var mongoUser = builder.AddParameter("mongo-user", secret: false);
builder.Configuration["Parameters:mongo-user"] = "admin";

var mongoPassword = builder.AddParameter("mongo-password", secret: true);
builder.Configuration["Parameters:mongo-password"] = "password";

var mongo = builder.AddMongoDB("mongodb", 27018, mongoUser, mongoPassword);
var mongoDbName = mongo.AddDatabase("OrderHub");

// Produtor de mensagens Kafka (executa continuamente)
var kafkaProducer = builder.AddExecutable("kafka-producer-simulator", "dotnet", workingDirectory: "../KafkaSimulator", "run")
    .WithReference(kafka)
    .WithReference(kafka2)
    .WithEnvironment("KAFKA1_BOOTSTRAP", kafka.Resource.ConnectionStringExpression)
    .WithEnvironment("KAFKA2_BOOTSTRAP", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("ENABLE_PRODUCER", "true")
    .WithEnvironment("MESSAGES_PER_SECOND", "1")
    .WithEnvironment("STARTUP_DELAY_SECONDS", "3")
    .WaitFor(kafka)
    .WaitFor(kafka2);

var worker = builder.AddProject<OrderHubPoc_EventConsumer>("order-hub-consumer")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Staging")
    .WithEnvironment("kafka__OrderConsumer__bootstrapServers", kafka.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__OrderConsumer__topic", "order_events")
    .WithEnvironment("kafka__PaymentConsumer__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__PaymentConsumer__topic", "payment_events")
    .WithEnvironment("kafka__OrderCreated__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__OrderCreated__topic", "order_created")
    .WithEnvironment("kafka__DeliveryCreated__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__DeliveryCreated__topic", "delivery_created")
    .WithEnvironment("kafka__PaymentApproved__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__PaymentApproved__topic", "payment_approved")
    .WithEnvironment("kafka__PaymentRejected__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__PaymentRejected__topic", "payment_rejected")
    
    .WithEnvironment("kafka__fallback__bootstrapServers", kafka.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__fallback__topic", "fallback_topic")
    .WithEnvironment("ConnectionStrings__MongoOrderHub", mongoDbName.Resource.ConnectionStringExpression)
    .WithEnvironment("ConnectionStrings__PostgresOrderHub", connectionStringPostgresOrderHub)
    .WithReference(kafka)
    .WithReference(kafka2)
    .WithReference(mongoDbName)
    .WaitFor(kafka)
    .WaitFor(kafka2)
    .WaitFor(mongo)
    // .WaitFor(kafkaProducer)
    .WaitFor(postgres)
    .WithReference(postgres);

// API for manual event testing
var api = builder.AddProject<OrderHubPoc_Api>("order-hub-api")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("kafka__OrderCreated__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__OrderCreated__topic", "order_created")
    .WithEnvironment("kafka__DeliveryCreated__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__DeliveryCreated__topic", "delivery_created")
    .WithEnvironment("kafka__PaymentApproved__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__PaymentApproved__topic", "payment_approved")
    .WithEnvironment("kafka__PaymentRejected__bootstrapServers", kafka2.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__PaymentRejected__topic", "payment_rejected")
    
    .WithEnvironment("kafka__fallback__bootstrapServers", kafka.Resource.ConnectionStringExpression)
    .WithEnvironment("kafka__fallback__topic", "fallback_topic")
    .WithEnvironment("ConnectionStrings__PostgresOrderHub", connectionStringPostgresOrderHub)
    .WithEnvironment("ConnectionStrings__MongoOrderHub", mongoDbName.Resource.ConnectionStringExpression)
    .WithReference(mongoDbName)
    .WithReference(postgres)
    .WaitFor(postgres)
    .WaitFor(mongo);


await builder.Build().RunAsync();