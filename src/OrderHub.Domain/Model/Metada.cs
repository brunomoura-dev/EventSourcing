namespace OrderHub.Domain.Model;

public class Metada
{
    public int Version { get; set; }
    public string? LastTraceId { get; set; }
    public string? LastSpanId { get; set; }
}