namespace OrderHub.Domain.Model.Events;

public class MetadataEvents
{
    public string TraceId { get; set; } = Guid.NewGuid().ToString();
}