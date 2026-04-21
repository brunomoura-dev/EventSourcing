using System.Diagnostics;
using OpenTelemetry;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Processors;

/// <summary>
/// Processor to enrich MongoDB spans with the correct 'db.system' attribute
/// This ensures all MongoDB operations are correctly identified as "mongodb" in traces
/// </summary>
public class MongoDbEnrichingProcessor : BaseProcessor<Activity>
{
    private const string DbSystemAttribute = "db.system";
    private const string MongoDbSystem = "mongodb";
    private const string DbNameAttribute = "db.name";
    private const string DbOperationAttribute = "db.operation";
    private const string DbMongoDbCollectionAttribute = "db.mongodb.collection";
    
    private static readonly HashSet<string> MongoDbSources =
    [
        "MongoDB.Driver.Core.Extensions.DiagnosticSources",
        "MongoDB.Driver"
    ];

    public override void OnStart(Activity activity)
        => EnrichMongoDbActivity(activity);

    public override void OnEnd(Activity activity)
        => EnrichMongoDbActivity(activity);

    private static void EnrichMongoDbActivity(Activity? activity)
    {
        if (activity == null) return;
        
        var isMongoSource = MongoDbSources.Any(s => activity.Source.Name.Contains(s, StringComparison.OrdinalIgnoreCase));

        // Check if this looks like a MongoDB operation by tags
        var hasMongoCollection = activity.GetTagItem(DbMongoDbCollectionAttribute) != null;
        var hasMongoLikeOperation = activity.OperationName?.Contains("mongodb", StringComparison.OrdinalIgnoreCase) == true ||
                                    activity.DisplayName?.Contains("mongodb", StringComparison.OrdinalIgnoreCase) == true;

        // Check if db.system is missing or incorrect
        var currentDbSystem = activity.GetTagItem(DbSystemAttribute)?.ToString();
        var needsEnrichment = isMongoSource || hasMongoCollection || hasMongoLikeOperation;

        if (needsEnrichment && (string.IsNullOrEmpty(currentDbSystem) || currentDbSystem == "unknown"))
            activity.SetTag(DbSystemAttribute, MongoDbSystem);

        // Also check for activities that look like database operations without db.system
        if (string.IsNullOrEmpty(currentDbSystem) && LooksLikeMongoDbOperation(activity))
            activity.SetTag(DbSystemAttribute, MongoDbSystem);
    }

    private static bool LooksLikeMongoDbOperation(Activity activity)
    {
        // Check common MongoDB operation patterns
        var operationName = activity.OperationName?.ToLowerInvariant() ?? "";
        var displayName = activity.DisplayName?.ToLowerInvariant() ?? "";

        var mongoOperations = new[] { "find", "insert", "update", "delete", "aggregate", "count", "distinct" };
        
        foreach (var op in mongoOperations)
        {
            if (operationName.Contains(op) || displayName.Contains(op))
            {
                // Additional check: has mongodb-like tags
                if (activity.GetTagItem(DbMongoDbCollectionAttribute) != null ||
                    activity.GetTagItem("db.collection") != null ||
                    activity.GetTagItem("mongodb.collection") != null)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

