using OrderHub.Domain.Contracts;

namespace OrderHubPoc.Application.Handlers.Payment.Request;

public record PaymentCommand : IRequest<long>
{
    public long OrderId { get; set; }
    
    public IEnumerable<Payment>? Payments { get; set; }
}

public record Payment
{
    public long Id { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public DateTime? FailureDate { get; set; }
    public string Reason { get; set; } = null!;
    public decimal Installments { get; set; }
    public int PaymentTypeId { get; set; }
    public string PaymentType { get; set; } = null!;
    public string PaymentStatus { get; set; } = null!;
}