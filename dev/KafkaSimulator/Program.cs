using Confluent.Kafka;
using Confluent.Kafka.Admin;
using KafkaSimulator.Generators;
using KafkaSimulator.Producers;

Console.WriteLine("🚀 Kafka Topic Creator & Message Producer - Iniciando...");

var kafka1Bootstrap = Environment.GetEnvironmentVariable("KAFKA1_BOOTSTRAP");
var kafka2Bootstrap = Environment.GetEnvironmentVariable("KAFKA2_BOOTSTRAP");
var enableProducer = Environment.GetEnvironmentVariable("ENABLE_PRODUCER")?.ToLower() == "true";
var messagesPerSecond = int.TryParse(Environment.GetEnvironmentVariable("MESSAGES_PER_SECOND"), out var mps) ? mps : 20;
var startupDelaySeconds = int.TryParse(Environment.GetEnvironmentVariable("STARTUP_DELAY_SECONDS"), out var delay) ? delay : 5;

Console.WriteLine($"📍 Kafka1 Bootstrap: {kafka1Bootstrap}");
Console.WriteLine($"📍 Kafka2 Bootstrap: {kafka2Bootstrap}");
Console.WriteLine($"📊 Produtor: {(enableProducer ? "HABILITADO" : "DESABILITADO")}");
Console.WriteLine($"📊 Taxa de mensagens: {messagesPerSecond} msg/s por tópico");
Console.WriteLine($"⏱️  Delay de inicialização: {startupDelaySeconds} segundos");

if (string.IsNullOrWhiteSpace(kafka1Bootstrap) || string.IsNullOrWhiteSpace(kafka2Bootstrap))
{
    Console.WriteLine("❌ Variáveis de ambiente KAFKA1_BOOTSTRAP e/ou KAFKA2_BOOTSTRAP não encontradas!");
    return 1;
}

// Aguardar um tempo configurável para garantir que os Kafkas estejam prontos
Console.WriteLine($"⏳ Aguardando {startupDelaySeconds} segundos antes de criar tópicos e iniciar produção...");
await Task.Delay(TimeSpan.FromSeconds(startupDelaySeconds));

// Tópicos para Kafka 1 (FTB)
var kafka1Topics = new[]
{
    "order_events"
};

// Tópicos para Kafka 2 (PVE)
var kafka2Topics = new[]
{
    "payment_events",
};

var success = true;

// Criar tópicos no Kafka 1
Console.WriteLine($"\n📝 Criando tópicos no Kafka1 ({kafka1Bootstrap})...");
if (!await CreateTopicsAsync(kafka1Bootstrap, kafka1Topics))
{
    success = false;
}

// Criar tópicos no Kafka 2
Console.WriteLine($"\n📝 Criando tópicos no Kafka2 ({kafka2Bootstrap})...");
if (!await CreateTopicsAsync(kafka2Bootstrap, kafka2Topics))
{
    success = false;
}

Console.WriteLine(success ? "\n✅ Todos os tópicos foram criados com sucesso!" : "\n⚠️ Alguns tópicos não puderam ser criados, mas serão criados automaticamente quando necessário.");

// Se o produtor está habilitado, iniciar a produção de mensagens
if (enableProducer)
{
    Console.WriteLine("\n🎬 Iniciando produção de mensagens...\n");
    
    using var cts = new CancellationTokenSource();
    
    // Capturar Ctrl+C para encerramento gracioso
    Console.CancelKeyPress += (sender, e) =>
    {
        Console.WriteLine("\n⏹️  Solicitação de parada recebida. Encerrando produtores...");
        e.Cancel = true;
        cts.Cancel();
    };

    var producerTasks = new List<Task>
    {
        // Produtores para Kafka 1 (FTB)
        new MessageProducer(
            kafka1Bootstrap,
            "order_events",
            messagesPerSecond,
            OrderCommandGenerator.Generate,
            cts.Token
        ).StartProducingAsync(),
        

        // Produtores para Kafka 2 (PVE)
        new MessageProducer(
            kafka2Bootstrap,
            "payment_events",
            messagesPerSecond,
            PaymentCommandGenerator.Generate,
            cts.Token
        ).StartProducingAsync(),
    };

    try
    {
        await Task.WhenAll(producerTasks);
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("\n✅ Produtores encerrados com sucesso!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\n❌ Erro durante a produção: {ex.Message}");
        return 1;
    }
}
else
{
    Console.WriteLine("\nℹ️  Produtor desabilitado. Configure ENABLE_PRODUCER=true para habilitar.");
}

return 0;

static async Task<bool> CreateTopicsAsync(string bootstrapServers, string[] topics)
{
    var config = new AdminClientConfig
    {
        BootstrapServers = bootstrapServers,
        SocketTimeoutMs = 10000
    };

    try
    {
        using var adminClient = new AdminClientBuilder(config).Build();

        Console.WriteLine($"  🔍 Verificando tópicos existentes...");
        var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(10));
        var existingTopics = new HashSet<string>(metadata.Topics.Select(t => t.Topic));

        var topicsToCreate = topics.Where(t => !existingTopics.Contains(t)).ToList();

        if (topicsToCreate.Count == 0)
        {
            Console.WriteLine($"  ✅ Todos os {topics.Length} tópicos já existem!");
            return true;
        }

        var topicSpecs = topicsToCreate.Select(topic => new TopicSpecification
        {
            Name = topic,
            NumPartitions = 3,
            ReplicationFactor = 1
        }).ToList();

        Console.WriteLine($"  📝 Criando {topicsToCreate.Count} tópicos:");
        foreach (var topic in topicsToCreate)
        {
            Console.WriteLine($"     - {topic}");
        }

        await adminClient.CreateTopicsAsync(topicSpecs, new CreateTopicsOptions
        {
            RequestTimeout = TimeSpan.FromSeconds(30)
        });

        Console.WriteLine($"  ✅ Tópicos criados com sucesso!");
        return true;
    }
    catch (CreateTopicsException ex)
    {
        var hasErrors = false;
        foreach (var result in ex.Results)
        {
            if (result.Error.Code == ErrorCode.TopicAlreadyExists)
            {
                Console.WriteLine($"  ℹ️  Tópico já existe: {result.Topic}");
            }
            else
            {
                Console.WriteLine($"  ❌ Erro ao criar tópico {result.Topic}: {result.Error.Reason}");
                hasErrors = true;
            }
        }
        return !hasErrors;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ⚠️  Erro ao conectar ao cluster: {ex.Message}");
        Console.WriteLine($"  ℹ️  Os tópicos serão criados automaticamente quando forem usados.");
        return false;
    }
}

