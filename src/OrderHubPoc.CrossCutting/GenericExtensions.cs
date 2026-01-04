using System.Text.Json;

namespace OrderHubPoc.CrossCutting;

public static class GenericExtensions
{
    extension<T>(T obj) where T : class
    {
        public string ToJson()
        {
            return JsonSerializer.Serialize(obj, JsonSerializer<T>.Options);
        }
    }
}