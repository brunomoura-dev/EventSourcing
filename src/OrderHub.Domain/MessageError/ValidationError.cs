namespace OrderHub.Domain.MessageError;

public record ValidationError(string Message, string? Code =null )
{
    public string Message { get; set; } = Message;
    public string? Code { get; set; } = Code;

    public override string ToString()
    {
        return $"[{Code}] :: {Message}]";
    }
}