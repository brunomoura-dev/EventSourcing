using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderHub.Domain.Contracts;
using OrderHubPoc.Application.Features.Mediator;
using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Infrastructure.Streams;

namespace OrderHubPoc.Ioc.Extensions;

public static class DefaultExtension
{
    extension(IHostApplicationBuilder builder)
    {
        public void ConfigureKafkaProducerDefaults()
        {
            builder.Services.AddSingleton<IStreamProducer, KafkaProducerContext>();
        }
        
        public void ConfigureMediator()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.FullName))
                .ToArray();

            builder.Services.AddSingleton<IMediator, Mediator>();
            RegisterHandlers(builder.Services, assemblies, typeof(INotificationHandler<>));
            RegisterHandlers(builder.Services, assemblies, typeof(IRequestHandler<,>));
        }
        
        public void ConfigureServicesApplication()
        {
            // builder.Services.AddSingleton<IOrderMongoService, OrderMongoService>();
        }
    }
    
    private static void RegisterHandlers(IServiceCollection services, Assembly[] assemblies, Type handlerInterface)
    {
        var types = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetInterfaces()
                .Any(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == handlerInterface))
            .ToList();

        foreach (var type in types)
        {
            var interfaces = type.GetInterfaces()
                .Where(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == handlerInterface);

            foreach (var @interface in interfaces)
                services.AddScoped(@interface, type);
        }
    }
}