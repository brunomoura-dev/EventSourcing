using OrderHubPoc.Application.Handlers.Order;
using OrderHubPoc.Application.Handlers.Payment;
using OrderHubPoc.Application.Handlers.Payment.Request;
using OrderHubPoc.CrossCutting.Options;
using OrderHubPoc.EventConsumer.Consumers;
using OrderHubPoc.Ioc.Extensions;
using Reactive.Kafka.Extensions;

namespace OrderHubPoc.EventConsumer.Extensions;

public static class KafkaExtension
{
    extension(IHostApplicationBuilder builder)
    {
        public void ConfigureKafka()
        {
            var kafkaSettingsSection = builder.Configuration.GetRequiredSection("Kafka");
            var kafkaSettings = kafkaSettingsSection.Get<KafkaOption>();
            if (kafkaSettings is null)
                throw new InvalidOperationException("Kafka settings cannot be null");
            builder.Services.Configure<KafkaOption>(kafkaSettingsSection);
            builder.Services.AddReactiveKafka((p, configurator) => {
                configurator.AddConsumerPerPartition<OrderConsumer, OrderCommand>(kafkaSettings.OrderConsumer.BootstrapServers, (_, c) =>
                {
                    c.Topic = kafkaSettings.OrderConsumer.Topic;
                    c.ConsumerConfig.GroupId = kafkaSettings.OrderConsumer.GroupId;
                    c.ConsumerConfig.Debug = "protocol";
                    c.ConsumerConfig.ClientId = kafkaSettings.ClientId;
                });
                
                configurator.AddConsumerPerPartition<PaymentConsumer, PaymentCommand>(kafkaSettings.PaymentConsumer.BootstrapServers, (_, c) =>
                {
                    c.Topic = kafkaSettings.PaymentConsumer.Topic;
                    c.ConsumerConfig.GroupId = kafkaSettings.PaymentConsumer.GroupId;
                    c.ConsumerConfig.Debug = "protocol";
                    c.ConsumerConfig.ClientId = kafkaSettings.ClientId;
                });
            
            });  
            
            builder.ConfigureKafkaProducerDefaults();
        }
    }
}