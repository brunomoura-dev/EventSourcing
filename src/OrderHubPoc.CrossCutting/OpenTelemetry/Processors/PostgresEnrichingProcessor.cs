using System.Diagnostics;
using OpenTelemetry;

namespace OrderHubPoc.CrossCutting.OpenTelemetry.Processors;

/// <summary>
/// Processor to enrich PostgreSQL/Npgsql spans with the correct ` db.system ` attribute
/// This ensures all PostgreSQL operations are correctly identified as "postgresql" in traces
/// </summary>
public class PostgresEnrichingProcessor : BaseProcessor<Activity>
{
    private const string DbSystemAttribute = "db.system";
    private const string PostgresDbSystem = "postgresql";
    private const string DbNameAttribute = "db.name";
    private const string DbStatementAttribute = "db.statement";
    
    private static readonly HashSet<string> PostgresSources =
    [
        "Npgsql",
        "Marten",
        "Marten.Events",
        "Marten.IDocumentSession"
    ];
    
    private static readonly string[] PostgresKeywords =
    [
        "mt_events", // Marten events table
        "mt_doc_", // Marten document tables
        "mt_streams", // Marten streams table
        "order_hub.", // Our schema
        "seq_id", // Marten sequence
        "pg_", // PostgreSQL system
        "information_schema"
    ];

    public override void OnStart(Activity activity) => EnrichPostgresActivity(activity);

    public override void OnEnd(Activity activity) => EnrichPostgresActivity(activity);

    private static void EnrichPostgresActivity(Activity? activity)
    {
        if (activity == null) return;
        
        var currentDbSystem = activity.GetTagItem(DbSystemAttribute)?.ToString();
        if (currentDbSystem == PostgresDbSystem)
            return;
        
        var isPostgresSource = PostgresSources.Any(s => activity.Source.Name.Contains(s, StringComparison.OrdinalIgnoreCase));
        
        var dbStatement = activity.GetTagItem(DbStatementAttribute)?.ToString() ?? "";
        var hasPostgresStatement = PostgresKeywords.Any(kw => 
            dbStatement.Contains(kw, StringComparison.OrdinalIgnoreCase));
        
        var operationName = activity.OperationName?.ToLowerInvariant() ?? "";
        var displayName = activity.DisplayName?.ToLowerInvariant() ?? "";
        var hasNpgsqlPattern = operationName.Contains("npgsql") || 
                               displayName.Contains("npgsql") ||
                               operationName.Contains("postgres") ||
                               displayName.Contains("postgres");

        // Check for Marten-specific patterns
        var hasMartenPattern = operationName.Contains("marten") ||
                               displayName.Contains("marten") ||
                               dbStatement.Contains("mt_", StringComparison.OrdinalIgnoreCase);

        // If any indicator suggests PostgreSQL and db.system is missing/wrong
        var needsEnrichment = isPostgresSource || hasPostgresStatement || hasNpgsqlPattern || hasMartenPattern;

        if (needsEnrichment && (string.IsNullOrEmpty(currentDbSystem) || currentDbSystem == "unknown"))
            activity.SetTag(DbSystemAttribute, PostgresDbSystem);

        if (string.IsNullOrEmpty(currentDbSystem) && LooksLikePostgresOperation(activity))
            activity.SetTag(DbSystemAttribute, PostgresDbSystem);
    }

    private static bool LooksLikePostgresOperation(Activity activity)
    {
        var statement = activity.GetTagItem(DbStatementAttribute)?.ToString() ?? 
                       activity.GetTagItem("db.query.text")?.ToString() ?? "";

        if (string.IsNullOrEmpty(statement))
            return false;
        
        var postgresPatterns = new[]
        {
            "SELECT", "INSERT", "UPDATE", "DELETE",
            "RETURNING", // PostgreSQL specific
            "ON CONFLICT", // PostgreSQL upsert
            "::jsonb", "::json", // PostgreSQL type casts
            "->", "->>", // PostgreSQL JSON operators
            "lead(", "lag(", "over (", // Window functions (common in Marten)
            "mt_", // Marten tables
            "order_hub." // Our schema
        };

        return postgresPatterns.Any(p => statement.Contains(p, StringComparison.OrdinalIgnoreCase));
    }
}

