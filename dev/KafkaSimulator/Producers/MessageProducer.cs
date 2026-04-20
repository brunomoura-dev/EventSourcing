using System.Text.Json;
using Bogus;
using Confluent.Kafka;

namespace KafkaSimulator.Producers;

public class MessageProducer
{
    private readonly string _bootstrapServers;
    private readonly string _topic;
    private readonly int _messagesPerSecond;
    private readonly Func<Faker, object> _messageGenerator;
    private readonly CancellationToken _cancellationToken;

    public MessageProducer(
        string bootstrapServers, 
        string topic, 
        int messagesPerSecond,
        Func<Faker, object> messageGenerator,
        CancellationToken cancellationToken)
    {
        _bootstrapServers = bootstrapServers;
        _topic = topic;
        _messagesPerSecond = messagesPerSecond;
        _messageGenerator = messageGenerator;
        _cancellationToken = cancellationToken;
    }

    public async Task StartProducingAsync()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = _bootstrapServers,
            Acks = Acks.Leader,
            MessageTimeoutMs = 30000,
            CompressionType = CompressionType.Snappy
        };

        using var producer = new ProducerBuilder<Null, string>(config).Build();
        
        var faker = new Faker("pt_BR");
        var delayBetweenMessages = TimeSpan.FromMilliseconds(1000.0 / _messagesPerSecond);
        
        Console.WriteLine($"🚀 Iniciando produção de mensagens para tópico '{_topic}' em {_bootstrapServers}");
        Console.WriteLine($"📊 Taxa: {_messagesPerSecond} msg/s");

        var messageCount = 0;
        var startTime = DateTime.UtcNow;

        try
        {
            while (!_cancellationToken.IsCancellationRequested)
            {
                var message = _messageGenerator(faker);
                var json = JsonSerializer.Serialize(message);
                Console.WriteLine(json);
                await producer.ProduceAsync(_topic, new Message<Null, string>
                {
                    Value = json
                }, _cancellationToken);

                messageCount++;

                if (messageCount % 100 == 0)
                {
                    var elapsed = DateTime.UtcNow - startTime;
                    var rate = messageCount / elapsed.TotalSeconds;
                    Console.WriteLine($"📨 [{_topic}] {messageCount} mensagens enviadas | Taxa atual: {rate:F2} msg/s");
                }

                await Task.Delay(delayBetweenMessages, _cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"⏹️  [{_topic}] Produção interrompida. Total de mensagens: {messageCount}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ [{_topic}] Erro durante a produção: {ex.Message}");
            Console.WriteLine(JsonSerializer.Serialize(ex).ToString());
            throw;
        }
        finally
        {
            producer.Flush(TimeSpan.FromSeconds(10));
        }
    }
}

