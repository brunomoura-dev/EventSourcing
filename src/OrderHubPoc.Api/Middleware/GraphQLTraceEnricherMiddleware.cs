using System.Diagnostics;

namespace OrderHubPoc.Api.Middleware;

/// <summary>
/// Middleware to enrich OpenTelemetry traces with GraphQL operation details
/// </summary>
/// <param name="next"></param>
public class GraphQlTraceEnricherMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/graphql"))
        {
            await next(context);
            return;
        }
        
        context.Request.EnableBuffering();

        string? operationName = null;
        string? operationType = null;

        try
        {
            if (context.Request.ContentLength > 0)
            {
                using var reader = new StreamReader(
                    context.Request.Body, 
                    leaveOpen: true);
                
                var body = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0;
                
                var (opName, opType, queryName) = ParseGraphQlRequest(body);
                operationName = opName ?? queryName;
                operationType = opType;
            }
        }
        catch
        {
            // Ignore
        }
        
        var activity = Activity.Current;
        if (activity != null)
        {
            if (!string.IsNullOrEmpty(operationName))
            {
                activity.SetTag("graphql.operation.name", operationName);
                activity.DisplayName = $"GraphQL {operationType ?? "Query"}: {operationName}";
            }
            else
            {
                activity.DisplayName = $"GraphQL {operationType ?? "Query"}";
            }

            if (!string.IsNullOrEmpty(operationType))
            {
                activity.SetTag("graphql.operation.type", operationType);
            }

            activity.SetTag("graphql.endpoint", "/graphql");
        }

        await next(context);
        
        if (activity != null && context.Response.StatusCode >= 400)
            activity.SetTag("graphql.error", true);
    }

    private static (string? operationName, string? operationType, string? queryName) ParseGraphQlRequest(string body)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(body);
            var root = doc.RootElement;

            string? operationName = null;
            string? operationType = null;
            string? queryName = null;
            
            if (root.TryGetProperty("operationName", out var opNameElement) && 
                opNameElement.ValueKind == System.Text.Json.JsonValueKind.String)
                operationName = opNameElement.GetString();
            
            if (root.TryGetProperty("query", out var queryElement) && 
                queryElement.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                var query = queryElement.GetString() ?? "";
                
                var trimmedQuery = query.TrimStart();
                if (trimmedQuery.StartsWith("mutation", StringComparison.OrdinalIgnoreCase))
                {
                    operationType = "Mutation";
                }
                else if (trimmedQuery.StartsWith("subscription", StringComparison.OrdinalIgnoreCase))
                {
                    operationType = "Subscription";
                }
                else
                {
                    operationType = "Query";
                }

                if (string.IsNullOrEmpty(operationName))
                    queryName = ExtractFirstFieldName(query);
            }

            return (operationName, operationType, queryName);
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static string? ExtractFirstFieldName(string query)
    {
        try
        {
            var braceIndex = query.IndexOf('{');
            if (braceIndex == -1) return null;

            var afterBrace = query[(braceIndex + 1)..].TrimStart();
            
            if (afterBrace.StartsWith('{'))
            {
                braceIndex = afterBrace.IndexOf('{');
                afterBrace = afterBrace[(braceIndex + 1)..].TrimStart();
            }
            
            var fieldName = new string(afterBrace.TakeWhile(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            
            return string.IsNullOrEmpty(fieldName) ? null : fieldName;
        }
        catch
        {
            return null;
        }
    }
}


public static class GraphQlTraceEnricherMiddlewareExtensions
{
    /// <summary>
    /// Adds middleware to enrich OpenTelemetry traces with GraphQL operation details
    /// </summary>
    /// <param name="app"></param>
    /// <returns></returns>
    public static IApplicationBuilder UseGraphQlTraceEnricher(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GraphQlTraceEnricherMiddleware>();
    }
}

