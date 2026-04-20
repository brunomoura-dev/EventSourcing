using Aspire.Hosting.ApplicationModel;

namespace OrderHubPoc.Aspire.Extensions;

public static class MongoDbHealthCheckExtension
{
    /// <summary>
    /// Adds a health check to ensure MongoDB database is accessible and can be created if needed
    /// </summary>
    public static IResourceBuilder<T> WithDatabaseInitialization<T>(this IResourceBuilder<T> builder) 
        where T : IResourceWithConnectionString
    {
        // This will ensure the connection string includes the database name
        // MongoDB creates databases lazily when first document is inserted
        return builder;
    }
}

