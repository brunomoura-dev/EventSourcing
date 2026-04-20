# Agregação de Eventos com Marten Projections

## Visão Geral

Este projeto utiliza **Marten** para Event Sourcing com PostgreSQL. Os eventos `OrderCommand` são armazenados no event store e automaticamente agregados em um único registro por `OrderId` usando **Projections**.

## Como Funciona

### 1. Event Store
Quando um `OrderCommand` é recebido, ele é armazenado como um evento no stream:

```csharp
public async Task<long> Handle(OrderCommand request, CancellationToken cancellationToken)
{
    session.Events.Append(request.OrderId.ToString(), request);
    await session.SaveChangesAsync(cancellationToken);
    
    return request.OrderId;
}
```

### 2. Projection (Agregação)
O `OrderProjection` automaticamente agrega os eventos em um único registro `Order`:

- **Create**: Quando o primeiro evento `OrderCommand` chega para um `OrderId`, cria um novo registro `Order`
- **Apply**: Quando eventos subsequentes chegam para o mesmo `OrderId`, atualiza o registro existente

```csharp
public class OrderProjection : SingleStreamProjection<OrderHub.Domain.Model.Order, long>
{
    // Cria novo Order quando primeiro evento chega
    public static Order Create(OrderCommand @event) { ... }
    
    // Atualiza Order existente com eventos subsequentes
    public Order Apply(OrderCommand @event, Order current) { ... }
}
```

### 3. Configuração
A projection é registrada como **Inline** no Marten, o que significa que a agregação acontece **de forma síncrona** durante o salvamento do evento:

```csharp
options.Projections.Add<OrderProjection>(ProjectionLifecycle.Inline);
```

## Tipos de Projection Lifecycle

- **Inline**: Executa de forma síncrona na mesma transação (usado neste projeto)
- **Async**: Executa de forma assíncrona em background
- **Live**: Mantém agregações em memória

## Como Consultar os Dados Agregados

### Consultar Order por ID

```csharp
public class OrderQueryHandler
{
    private readonly IDocumentSession _session;
    
    public async Task<Order?> GetOrderById(long orderId)
    {
        return await _session.LoadAsync<Order>(orderId);
    }
}
```

### Consultar todos os Orders

```csharp
public async Task<List<Order>> GetAllOrders()
{
    return await _session.Query<Order>().ToListAsync();
}
```

### Consultar Orders por Cliente

```csharp
public async Task<List<Order>> GetOrdersByCustomer(long customerId)
{
    return await _session.Query<Order>()
        .Where(o => o.CustomerId == customerId)
        .ToListAsync();
}
```

## Estrutura do Banco de Dados

O Marten cria automaticamente no PostgreSQL:

1. **Tabela de Eventos** (`mt_events`): Armazena todos os eventos `OrderCommand`
2. **Tabela de Streams** (`mt_streams`): Gerencia os streams de eventos
3. **Tabela de Agregação** (`order_hub.mt_doc_order`): Armazena os registros agregados de `Order`

## Modelo de Dados

### Evento (OrderCommand)
```csharp
public record OrderCommand : IRequest<long>
{
    public long OrderId { get; init; }
    public long CustomerId { get; set; }
    public string CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public ShippingAddress? ShippingAddress { get; set; }
}
```

### Agregação (Order)
```csharp
public class Order
{
    public long Id { get; set; }
    public long CustomerId { get; set; }
    public string CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public ShippingAddress? ShippingAddress { get; set; }
    public int Version { get; set; }
    public DateTime LastUpdated { get; set; }
}
```

## Vantagens desta Abordagem

1. **Event Sourcing Completo**: Histórico completo de todos os eventos
2. **Consultas Rápidas**: Dados agregados prontos para leitura
3. **Versionamento**: Controle de versão automático dos agregados
4. **Auditoria**: Rastreamento completo de mudanças via event store
5. **CQRS Pattern**: Separação clara entre comandos (events) e consultas (aggregates)

## Exemplo de Fluxo Completo

1. **Evento 1**: `OrderCommand` com OrderId=1 → **Cria** registro Order com Id=1, Version=1
2. **Evento 2**: `OrderCommand` com OrderId=1 → **Atualiza** registro Order Id=1, Version=2
3. **Evento 3**: `OrderCommand` com OrderId=1 → **Atualiza** registro Order Id=1, Version=3
4. **Consulta**: `LoadAsync<Order>(1)` → Retorna Order agregado com Version=3

## Próximos Passos

Se você quiser também agregar dados no MongoDB (além do PostgreSQL), pode:

1. Criar um **Event Handler** que escuta eventos do Marten
2. Sincronizar os agregados para o MongoDB
3. Usar MongoDB para consultas específicas ou analytics

Exemplo:
```csharp
public class OrderEventHandler : INotificationHandler<OrderCreatedEvent>
{
    private readonly IMongoDatabase _mongoDb;
    
    public async Task Handle(OrderCreatedEvent notification, CancellationToken ct)
    {
        var collection = _mongoDb.GetCollection<Order>("orders");
        // Sincronizar com MongoDB
    }
}
```

