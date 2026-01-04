using System.Text.Json;
using Confluent.Kafka;

namespace OrderHubPoc.CrossCutting;

public class JsonSerializer<T> : ISerializer<T>
{
    public static readonly JsonSerializerOptions Options;
    static JsonSerializer()
    {
        Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }


    public byte[]? Serialize(T data, SerializationContext context)
    {
        return data == null ? null : JsonSerializer.SerializeToUtf8Bytes(data, Options);
    }
}