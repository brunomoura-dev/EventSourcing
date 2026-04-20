using System.Diagnostics;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;
using OrderHub.Domain.Model;
using OrderHubPoc.Application.Handlers.Payment.Request;
using Via.MongoDb.DbContext.Interfaces;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderProjection : IProjection
{
    private readonly IRepository<OrderHub.Domain.Model.Order> _repository;
    private readonly Dictionary<Type, Action<OrderHub.Domain.Model.Order, object>> _handlers;

    public OrderProjection(IRepository<OrderHub.Domain.Model.Order> repository)
    {
        _repository = repository;
        _handlers = new Dictionary<Type, Action<OrderHub.Domain.Model.Order, object>>
        {
            { typeof(OrderCommand), (m, e) => Apply(m, (IEvent<OrderCommand>)e) },
            { typeof(PaymentApproved), (m, e) => Apply(m, (IEvent<PaymentApproved>)e) },
            { typeof(PaymentRejected), (m, e) => Apply(m, (IEvent<PaymentRejected>)e) }
        };
    }

    public async Task ApplyAsync(IDocumentOperations operations, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    {
        foreach (var e in events)
        {
            var orderId = ExtractOrderId(e.Data);
            if (orderId == 0)
                continue;
            
            var order = await _repository.FindOneAsync(d => d.OrderId == orderId, cancellationToken: cancellation) 
                        ?? new OrderHub.Domain.Model.Order(orderId, true);
            
            var orderChanged = false;
            if (_handlers.TryGetValue(e.Data.GetType(), out var handler))
            {
                handler(order, e);
                orderChanged = true;
            }

            if (!orderChanged) continue;
            if (!order.IsNew)
            {
                await _repository.UpdateAsync(x => x.OrderId == order.OrderId, order, cancellation);
                continue;
            }
            
            await _repository.AddAsync(order, cancellation);
        }
    }
    
    private static long ExtractOrderId(object eventData)
    {
        return eventData switch
        {
            OrderCommand cmd => cmd.OrderId,
            PaymentCommand cmd => cmd.OrderId,
            _ => 0
        };
    }
    
    private void Apply(OrderHub.Domain.Model.Order model, IEvent<OrderCommand> e)
    {
        model.CustomerId = e.Data.CustomerId;
        model.CustomerName = e.Data.CustomerName;
        model.CreatedAt = e.Data.OrderDate;
        model.TotalAmount = e.Data.TotalAmount;
        model.ShippingAddress = e.Data.ShippingAddress != null 
            ? new OrderHub.Domain.Model.ShippingAddress
            {
                Street = e.Data.ShippingAddress.Street,
                City = e.Data.ShippingAddress.City,
                State = e.Data.ShippingAddress.State,
                ZipCode = e.Data.ShippingAddress.ZipCode,
                Country = e.Data.ShippingAddress.Country
            } 
            : null;
        UpdateMetadata(model, e);
    }
    
    private void Apply(OrderHub.Domain.Model.Order model, IEvent<PaymentApproved> e)
    {
        if(e.Data.Payments == null) 
            return;
        
        foreach (var payment in e.Data.Payments)
        {
            model.Payments.Add(new Payments
            {
                Id = payment.Id,
                PaymentDate = payment.PaymentDate,
                AmountPaid = payment.Amount
            });  
        }
        
        UpdateMetadata(model, e);
    }
    
    private void Apply(OrderHub.Domain.Model.Order model, IEvent<PaymentRejected> e)
    {
        if(e.Data.Payments == null) 
            return;
        
        foreach (var payment in e.Data.Payments)
        {
            if (model.Payments.FirstOrDefault(x => x.Id == payment.Id) is { } currentPayment)
            {
                currentPayment.Id = payment.Id;
                currentPayment.AmountPaid = payment.Amount;
                currentPayment.PaymentDate = payment.PaymentDate;
                
                continue;
            }
            model.Payments.Add(new Payments
            {
                Id = payment.Id,
                PaymentDate = payment.PaymentDate,
                AmountPaid = payment.Amount
            });  
        }
        
        UpdateMetadata(model, e);
    }

    private static void UpdateMetadata(OrderHub.Domain.Model.Order model, IEvent e)
    {
        model.UpdatedAt = DateTime.UtcNow;
        model.Metadata.Version++;
        model.Metadata.LastTraceId = e.GetHeader("trace-id")?.ToString() 
                                     ?? e.GetHeader("correlation-id")?.ToString() 
                                     ?? Guid.NewGuid().ToString();
        
        model.Metadata.LastSpanId = Activity.Current?.SpanId.ToString() 
                                    ?? e.GetHeader("span-id")?.ToString() 
                                    ?? Guid.NewGuid().ToString();
    }
}

