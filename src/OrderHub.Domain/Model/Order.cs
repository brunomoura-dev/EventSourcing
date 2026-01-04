namespace OrderHub.Domain.Model;

public record Order(long Id, string CustomerName, DateTime OrderDate, decimal TotalAmount);