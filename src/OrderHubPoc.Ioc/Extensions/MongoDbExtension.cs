using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoDB.Driver.Core.Extensions.DiagnosticSources;
using OrderHub.Domain.Model;
using Via.MongoDb.DbContext;
using Via.MongoDb.DbContext.Interfaces;

namespace OrderHubPoc.Ioc.Extensions;

public static class MongoDbExtension
{
    extension(IHostApplicationBuilder builder)
    {
        public void ConfigureMongoDb()
        {
            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
            
            var connectionString = builder.Configuration.GetConnectionString("MongoOrderHub");
            var mongoUrl = new MongoUrl(connectionString);
            var databaseName = mongoUrl.DatabaseName ?? throw new InvalidOperationException("Database name not found in connection string");
            var clientSettings = MongoClientSettings.FromUrl(mongoUrl);
            var options = new InstrumentationOptions 
            { 
                CaptureCommandText = true,
                ShouldStartActivity = @event => !"collectionToIgnore".Equals(@event.GetCollectionName())
            };
            clientSettings.ClusterConfigurator = cb => cb.Subscribe(new DiagnosticsActivityEventSubscriber(options));
            
            builder.Services.AddSingleton(typeof(IRepository<>), typeof(Repository<>));
            builder.Services.AddDbContext(new MongoClient(clientSettings), databaseName,
                builder => {
                    builder.RegisterCollection<Order>("Orders");
                });
        }
    }
}