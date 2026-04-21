using System.Diagnostics;
using JasperFx.Events;
using Marten;
using OrderHub.Domain.Model;
using OrderHubPoc.Application.Handlers.Payment.Request;

namespace OrderHubPoc.Application.Handlers.Order;

/// <summary>
/// Service for rebuilding Order snapshots from event history using Event Sourcing
/// </summary>
public class OrderSnapshotService(IDocumentSession session)
{
    /// <summary>
    /// Gets an Order snapshot at a specific version
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="version">The version number to rebuild to (1-based)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order state at the specified version, or null if not found</returns>
    public async Task<OrderSnapshot?> GetSnapshotAtVersionAsync(
        long orderId, 
        int version, 
        CancellationToken cancellationToken = default)
    {
        var events = await session.Events.FetchStreamAsync(
            orderId.ToString(), 
            version: version, 
            token: cancellationToken);

        if (events.Count == 0)
            return null;

        var order = ReplayEvents(orderId, events);
        
        return new OrderSnapshot
        {
            Order = order,
            Version = version,
            TotalVersions = await GetTotalVersionsAsync(orderId, cancellationToken),
            SnapshotTimestamp = events.Last().Timestamp,
            EventsApplied = events.Count
        };
    }

    /// <summary>
    /// Gets an Order snapshot at a specific point in time
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="timestamp">The timestamp to rebuild to</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order state at the specified timestamp, or null if not found</returns>
    public async Task<OrderSnapshot?> GetSnapshotAtTimestampAsync(
        long orderId, 
        DateTimeOffset timestamp, 
        CancellationToken cancellationToken = default)
    {
        var allEvents = await session.Events.FetchStreamAsync(
            orderId.ToString(), 
            token: cancellationToken);

        if (allEvents.Count == 0)
            return null;

        // Filter events up to the specified timestamp
        var eventsUntilTimestamp = allEvents
            .Where(e => e.Timestamp <= timestamp)
            .ToList();

        if (eventsUntilTimestamp.Count == 0)
            return null;

        var order = ReplayEvents(orderId, eventsUntilTimestamp);

        return new OrderSnapshot
        {
            Order = order,
            Version = eventsUntilTimestamp.Count,
            TotalVersions = allEvents.Count,
            SnapshotTimestamp = eventsUntilTimestamp.Last().Timestamp,
            RequestedTimestamp = timestamp,
            EventsApplied = eventsUntilTimestamp.Count
        };
    }

    /// <summary>
    /// Gets the complete history of Order snapshots (all versions)
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all Order snapshots from version 1 to current</returns>
    public async Task<List<OrderSnapshot>> GetAllSnapshotsAsync(
        long orderId, 
        CancellationToken cancellationToken = default)
    {
        var allEvents = await session.Events.FetchStreamAsync(
            orderId.ToString(), 
            token: cancellationToken);

        if (allEvents.Count == 0)
            return [];

        var snapshots = new List<OrderSnapshot>();
        var order = new OrderHub.Domain.Model.Order(orderId, true);

        for (var i = 0; i < allEvents.Count; i++)
        {
            ApplyEvent(order, allEvents[i]);
            
            // Create a copy for the snapshot
            snapshots.Add(new OrderSnapshot
            {
                Order = CloneOrder(order),
                Version = i + 1,
                TotalVersions = allEvents.Count,
                SnapshotTimestamp = allEvents[i].Timestamp,
                EventsApplied = i + 1,
                EventType = allEvents[i].Data.GetType().Name
            });
        }

        return snapshots;
    }

    /// <summary>
    /// Gets the raw event history for an order
    /// </summary>
    public async Task<List<OrderEvent>> GetEventHistoryAsync(
        long orderId,
        CancellationToken cancellationToken = default)
    {
        var events = await session.Events.FetchStreamAsync(
            orderId.ToString(),
            token: cancellationToken);

        return events.Select((e, index) => new OrderEvent
        {
            Sequence = index + 1,
            EventType = e.Data.GetType().Name,
            Timestamp = e.Timestamp,
            Data = e.Data
        }).ToList();
    }

    private async Task<int> GetTotalVersionsAsync(long orderId, CancellationToken cancellationToken)
    {
        var state = await session.Events.FetchStreamStateAsync(orderId.ToString(), cancellationToken);
        return (int)(state?.Version ?? 0);
    }

    private OrderHub.Domain.Model.Order ReplayEvents(long orderId, IReadOnlyList<IEvent> events)
    {
        var order = new OrderHub.Domain.Model.Order(orderId, true);

        foreach (var e in events)
        {
            ApplyEvent(order, e);
        }

        return order;
    }

    private void ApplyEvent(OrderHub.Domain.Model.Order order, IEvent e)
    {
        switch (e.Data)
        {
            case OrderCommand cmd:
                ApplyOrderCommand(order, cmd, e);
                break;
            case PaymentApproved payment:
                ApplyPaymentApproved(order, payment, e);
                break;
            case PaymentRejected payment:
                ApplyPaymentRejected(order, payment, e);
                break;
        }
    }

    private void ApplyOrderCommand(OrderHub.Domain.Model.Order order, OrderCommand cmd, IEvent e)
    {
        order.CustomerId = cmd.CustomerId;
        order.CustomerName = cmd.CustomerName;
        order.CreatedAt = cmd.OrderDate;
        order.TotalAmount = cmd.TotalAmount;
        order.ShippingAddress = cmd.ShippingAddress != null
            ? new OrderHub.Domain.Model.ShippingAddress
            {
                Street = cmd.ShippingAddress.Street,
                City = cmd.ShippingAddress.City,
                State = cmd.ShippingAddress.State,
                ZipCode = cmd.ShippingAddress.ZipCode,
                Country = cmd.ShippingAddress.Country
            }
            : null;
        UpdateMetadata(order, e);
    }

    private void ApplyPaymentApproved(OrderHub.Domain.Model.Order order, PaymentApproved payment, IEvent e)
    {
        if (payment.Payments == null)
            return;

        foreach (var p in payment.Payments)
        {
            order.Payments.Add(new Payments
            {
                Id = p.Id,
                PaymentDate = p.PaymentDate,
                AmountPaid = p.Amount
            });
        }
        UpdateMetadata(order, e);
    }

    private void ApplyPaymentRejected(OrderHub.Domain.Model.Order order, PaymentRejected payment, IEvent e)
    {
        if (payment.Payments == null)
            return;

        foreach (var p in payment.Payments)
        {
            var existingPayment = order.Payments.FirstOrDefault(x => x.Id == p.Id);
            if (existingPayment != null)
            {
                existingPayment.AmountPaid = p.Amount;
                existingPayment.PaymentDate = p.PaymentDate;
            }
            else
            {
                order.Payments.Add(new Payments
                {
                    Id = p.Id,
                    PaymentDate = p.PaymentDate,
                    AmountPaid = p.Amount
                });
            }
        }
        UpdateMetadata(order, e);
    }

    private static void UpdateMetadata(OrderHub.Domain.Model.Order order, IEvent e)
    {
        order.UpdatedAt = e.Timestamp.UtcDateTime;
        order.Metadata.Version++;
        order.Metadata.LastTraceId = e.GetHeader("trace-id")?.ToString()
                                     ?? e.GetHeader("correlation-id")?.ToString()
                                     ?? Guid.NewGuid().ToString();

        order.Metadata.LastSpanId = Activity.Current?.SpanId.ToString()
                                    ?? e.GetHeader("span-id")?.ToString()
                                    ?? Guid.NewGuid().ToString();
    }

    private static OrderHub.Domain.Model.Order CloneOrder(OrderHub.Domain.Model.Order source)
    {
        return new OrderHub.Domain.Model.Order(source.OrderId)
        {
            CustomerId = source.CustomerId,
            CustomerName = source.CustomerName,
            TotalAmount = source.TotalAmount,
            CreatedAt = source.CreatedAt,
            UpdatedAt = source.UpdatedAt,
            ShippingAddress = source.ShippingAddress != null
                ? new OrderHub.Domain.Model.ShippingAddress
                {
                    Street = source.ShippingAddress.Street,
                    City = source.ShippingAddress.City,
                    State = source.ShippingAddress.State,
                    ZipCode = source.ShippingAddress.ZipCode,
                    Country = source.ShippingAddress.Country
                }
                : null,
            Payments = source.Payments.Select(p => new Payments
            {
                Id = p.Id,
                AmountPaid = p.AmountPaid,
                PaymentDate = p.PaymentDate
            }).ToList(),
            Metadata = new Metada
            {
                Version = source.Metadata.Version,
                LastTraceId = source.Metadata.LastTraceId,
                LastSpanId = source.Metadata.LastSpanId
            }
        };
    }
}

/// <summary>
/// Represents an Order snapshot at a specific point in history
/// </summary>
public class OrderSnapshot
{
    /// <summary>
    /// The Order state at this snapshot
    /// </summary>
    public OrderHub.Domain.Model.Order Order { get; set; } = null!;

    /// <summary>
    /// The version number of this snapshot
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// Total number of versions available
    /// </summary>
    public int TotalVersions { get; set; }

    /// <summary>
    /// The timestamp when this snapshot was created
    /// </summary>
    public DateTimeOffset SnapshotTimestamp { get; set; }

    /// <summary>
    /// The requested timestamp (when querying by timestamp)
    /// </summary>
    public DateTimeOffset? RequestedTimestamp { get; set; }

    /// <summary>
    /// Number of events applied to reach this snapshot
    /// </summary>
    public int EventsApplied { get; set; }

    /// <summary>
    /// The type of event that created this version
    /// </summary>
    public string? EventType { get; set; }
}

/// <summary>
/// Represents an event in the Order history
/// </summary>
public class OrderEvent
{
    /// <summary>
    /// The sequence number of this event
    /// </summary>
    public int Sequence { get; set; }

    /// <summary>
    /// The type of event
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// When the event occurred
    /// </summary>
    public DateTimeOffset Timestamp { get; set; }

    /// <summary>
    /// The raw event data
    /// </summary>
    public object Data { get; set; } = null!;
}

