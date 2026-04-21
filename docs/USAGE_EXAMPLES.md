# Exemplos de Uso - Agregação de Eventos com Marten

## Exemplo Completo: Receber e Consultar Orders

### 1. Receber um Evento (já implementado)

```csharp
// OrderRequestHandler.cs
public class OrderRequestHandler : IRequestHandler<OrderCommand, long>
{
    private readonly IDocumentSession _session;
    private readonly IMediator _mediator;
    
    public async Task<long> Handle(OrderCommand request, CancellationToken ct)
    {
        // Salva o evento no stream - a projection executa automaticamente
        _session.Events.Append(request.OrderId.ToString(), request);
        await _session.SaveChangesAsync(ct);
        
        // Publica notificação para outros handlers
        await _mediator.Publish(new OrderCreatedEvent { OrderId = request.OrderId }, ct);
        
        return request.OrderId;
    }
}
```

### 2. Consultar Dados Agregados

```csharp
// Exemplo de uso em um controller ou endpoint
public class OrderController
{
    private readonly OrderQueryHandler _queryHandler;
    
    public OrderController(IDocumentSession session)
    {
        _queryHandler = new OrderQueryHandler(session);
    }
    
    // GET /api/orders/123
    public async Task<IActionResult> GetOrder(long id)
    {
        var order = await _queryHandler.GetOrderByIdAsync(id);
        
        if (order == null)
            return NotFound();
            
        return Ok(order);
    }
    
    // GET /api/orders/customer/456
    public async Task<IActionResult> GetCustomerOrders(long customerId)
    {
        var orders = await _queryHandler.GetOrdersByCustomerAsync(customerId);
        return Ok(orders);
    }
    
    // GET /api/orders/123/history
    public async Task<IActionResult> GetOrderHistory(long id)
    {
        var (order, events) = await _queryHandler.GetOrderWithHistoryAsync(id);
        
        if (order == null)
            return NotFound();
            
        return Ok(new 
        { 
            Order = order,
            History = events,
            TotalEvents = events.Count
        });
    }
}
```

## Cenário Real: Fluxo Completo

### Passo 1: Primeiro Evento Chega

```json
// Evento 1: OrderCommand
{
  "orderId": 1001,
  "customerId": 500,
  "customerName": "João Silva",
  "orderDate": "2026-01-04T10:00:00Z",
  "totalAmount": 150.00,
  "shippingAddress": {
    "street": "Rua A, 123",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01234-567",
    "country": "Brasil"
  }
}
```

**O que acontece:**
1. Evento salvo em `mt_events` com stream_id = "1001"
2. Projection `Create()` executada automaticamente
3. Registro criado em `mt_doc_order`:

```json
{
  "id": 1001,
  "customerId": 500,
  "customerName": "João Silva",
  "orderDate": "2026-01-04T10:00:00Z",
  "totalAmount": 150.00,
  "shippingAddress": { ... },
  "version": 1,
  "lastUpdated": "2026-01-04T10:00:01Z"
}
```

### Passo 2: Atualização do Pedido

```json
// Evento 2: OrderCommand (mesmo OrderId)
{
  "orderId": 1001,
  "customerId": 500,
  "customerName": "João Silva",
  "orderDate": "2026-01-04T10:00:00Z",
  "totalAmount": 200.00,  // <- Valor atualizado
  "shippingAddress": {
    "street": "Rua B, 456",  // <- Endereço atualizado
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01234-567",
    "country": "Brasil"
  }
}
```

**O que acontece:**
1. Evento salvo em `mt_events` (agora há 2 eventos no stream "1001")
2. Projection `Apply()` executada automaticamente
3. Registro em `mt_doc_order` **atualizado**:

```json
{
  "id": 1001,
  "customerId": 500,
  "customerName": "João Silva",
  "orderDate": "2026-01-04T10:00:00Z",
  "totalAmount": 200.00,  // <- Atualizado
  "shippingAddress": {    // <- Atualizado
    "street": "Rua B, 456",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01234-567",
    "country": "Brasil"
  },
  "version": 2,           // <- Incrementado
  "lastUpdated": "2026-01-04T10:05:30Z"  // <- Atualizado
}
```

### Passo 3: Consultas

```csharp
// Consultar o Order agregado (estado atual)
var order = await _queryHandler.GetOrderByIdAsync(1001);
// Retorna: Order com Version=2 e TotalAmount=200.00

// Consultar histórico completo de eventos
var events = await _queryHandler.GetOrderEventHistoryAsync(1001);
// Retorna: Lista com 2 eventos OrderCommand

// Ver evolução do pedido
foreach (var (evt, index) in events.Select((e, i) => (e, i)))
{
    Console.WriteLine($"Evento {index + 1}: TotalAmount={evt.TotalAmount}");
}
// Output:
// Evento 1: TotalAmount=150.00
// Evento 2: TotalAmount=200.00
```

## Consultas Avançadas

### Relatório: Orders acima de R$ 1000

```csharp
var highValueOrders = await _queryHandler.GetOrdersByMinAmountAsync(1000.00m);

foreach (var order in highValueOrders)
{
    Console.WriteLine($"Order #{order.Id}: {order.CustomerName} - R$ {order.TotalAmount:N2}");
}
```

### Relatório: Orders do Mês

```csharp
var startDate = new DateTime(2026, 1, 1);
var endDate = new DateTime(2026, 1, 31, 23, 59, 59);

var monthlyOrders = await _queryHandler.GetOrdersByDateRangeAsync(startDate, endDate);

var totalRevenue = monthlyOrders.Sum(o => o.TotalAmount);
Console.WriteLine($"Total de pedidos: {monthlyOrders.Count}");
Console.WriteLine($"Receita total: R$ {totalRevenue:N2}");
```

### Análise: Histórico de Mudanças

```csharp
var (order, history) = await _queryHandler.GetOrderWithHistoryAsync(1001);

Console.WriteLine($"Order #{order.Id} - Estado Atual:");
Console.WriteLine($"  Total: R$ {order.TotalAmount:N2}");
Console.WriteLine($"  Versão: {order.Version}");
Console.WriteLine($"\nHistórico de Mudanças ({history.Count} eventos):");

foreach (var (evt, index) in history.Select((e, i) => (e, i + 1)))
{
    Console.WriteLine($"  {index}. Total: R$ {evt.TotalAmount:N2} | Endereço: {evt.ShippingAddress?.Street}");
}

// Output:
// Order #1001 - Estado Atual:
//   Total: R$ 200,00
//   Versão: 2
//
// Histórico de Mudanças (2 eventos):
//   1. Total: R$ 150,00 | Endereço: Rua A, 123
//   2. Total: R$ 200,00 | Endereço: Rua B, 456
```

## Integração com API Minimal

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.ConfigurePostgres();

var app = builder.Build();

// Endpoints para Orders
app.MapGet("/api/orders/{id:long}", async (long id, IDocumentSession session) =>
{
    var handler = new OrderQueryHandler(session);
    var order = await handler.GetOrderByIdAsync(id);
    return order is not null ? Results.Ok(order) : Results.NotFound();
});

app.MapGet("/api/orders", async (IDocumentSession session) =>
{
    var handler = new OrderQueryHandler(session);
    var orders = await handler.GetAllOrdersAsync();
    return Results.Ok(orders);
});

app.MapGet("/api/orders/customer/{customerId:long}", async (long customerId, IDocumentSession session) =>
{
    var handler = new OrderQueryHandler(session);
    var orders = await handler.GetOrdersByCustomerAsync(customerId);
    return Results.Ok(orders);
});

app.MapGet("/api/orders/{id:long}/history", async (long id, IDocumentSession session) =>
{
    var handler = new OrderQueryHandler(session);
    var (order, events) = await handler.GetOrderWithHistoryAsync(id);
    
    if (order is null)
        return Results.NotFound();
    
    return Results.Ok(new 
    { 
        CurrentState = order,
        EventHistory = events,
        TotalVersions = order.Version,
        TotalEvents = events.Count
    });
});

app.Run();
```

## Testes Manuais

### Teste 1: Criar e Consultar
```bash
# 1. Enviar OrderCommand (via Kafka ou diretamente)
# 2. Consultar o Order
curl http://localhost:5000/api/orders/1001

# Resultado esperado: Order com Version=1
```

### Teste 2: Atualizar e Verificar Versão
```bash
# 1. Enviar outro OrderCommand com mesmo OrderId
# 2. Consultar novamente
curl http://localhost:5000/api/orders/1001

# Resultado esperado: Order com Version=2 e dados atualizados
```

### Teste 3: Verificar Histórico
```bash
curl http://localhost:5000/api/orders/1001/history

# Resultado esperado: JSON com CurrentState e EventHistory[]
```

## Troubleshooting

### Problema: Order não aparece após salvar evento

**Solução**: Verificar se a projection está registrada:
```csharp
// PostgresExtension.cs deve ter:
options.Projections.Add<OrderProjection>(ProjectionLifecycle.Inline);
```

### Problema: Version não incrementa

**Solução**: Verificar se o método `Apply()` está incrementando:
```csharp
public Order Apply(OrderCommand @event, Order current)
{
    // ...atualizar propriedades...
    current.Version++;  // <- Não esquecer!
    return current;
}
```

### Problema: Dados não persistem

**Solução**: Verificar se `SaveChangesAsync()` está sendo chamado:
```csharp
_session.Events.Append(orderId.ToString(), command);
await _session.SaveChangesAsync(cancellationToken); // <- Necessário!
```

## Performance Tips

### 1. Usar índices para consultas frequentes
```csharp
options.Schema.For<Order>()
    .Index(x => x.CustomerId)
    .Index(x => x.OrderDate)
    .Index(x => x.TotalAmount);
```

### 2. Usar projeções assíncronas para dados não-críticos
```csharp
// Se não precisa de consistência imediata
options.Projections.Add<OrderProjection>(ProjectionLifecycle.Async);
```

### 3. Limitar resultados em queries grandes
```csharp
var recentOrders = await _session.Query<Order>()
    .OrderByDescending(o => o.OrderDate)
    .Take(100)
    .ToListAsync();
```

## 📄 Paginação GraphQL

A API GraphQL suporta paginação offset nativa usando HotChocolate.

### Parâmetros Disponíveis

| Parâmetro | Tipo | Descrição |
|-----------|------|-----------|
| `skip` | Int | Número de itens a pular |
| `take` | Int | Quantidade por página (máx: 50) |

### Exemplo: Buscar Pedidos com Paginação

```graphql
query GetOrdersPaginated {
  orders(skip: 0, take: 10) {
    items {
      orderId
      customerName
      totalAmount
    }
    pageInfo {
      hasNextPage
      hasPreviousPage
    }
    totalCount
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orders": {
      "items": [
        {
          "orderId": 1001,
          "customerName": "João Silva",
          "totalAmount": 150.00
        },
        {
          "orderId": 1002,
          "customerName": "Maria Santos",
          "totalAmount": 250.00
        }
      ],
      "pageInfo": {
        "hasNextPage": true,
        "hasPreviousPage": false
      },
      "totalCount": 45
    }
  }
}
```

### Exemplo: Paginação com Filtros

```graphql
query GetCustomerOrdersPaginated {
  ordersByCustomer(customerId: 500, skip: 0, take: 5) {
    items {
      orderId
      totalAmount
      createdAt
    }
    totalCount
  }
}
```

### Exemplo: Navegar para Próxima Página

```graphql
# Página 1
query Page1 {
  orders(skip: 0, take: 10) {
    items { orderId }
    pageInfo { hasNextPage }
  }
}

# Página 2
query Page2 {
  orders(skip: 10, take: 10) {
    items { orderId }
    pageInfo { hasNextPage hasPreviousPage }
  }
}

# Página 3
query Page3 {
  orders(skip: 20, take: 10) {
    items { orderId }
    pageInfo { hasPreviousPage }
  }
}
```

### Calculando Total de Páginas

```javascript
const pageSize = 10;
const totalCount = response.data.orders.totalCount; // ex: 45
const totalPages = Math.ceil(totalCount / pageSize); // = 5 páginas

// Para ir para página N:
const skip = (pageNumber - 1) * pageSize;
```

### Endpoints com Paginação

Todos os endpoints de lista suportam paginação:

- `orders(skip, take)` - Todos os pedidos
- `ordersByCustomer(customerId, skip, take)` - Por cliente
- `ordersByCustomerName(customerName, skip, take)` - Por nome
- `ordersByMinAmount(minAmount, skip, take)` - Por valor mínimo
- `ordersByCity(city, skip, take)` - Por cidade

## 🕐 Event Sourcing: Snapshots

Graças ao poder do Event Sourcing, é possível obter snapshots de pedidos em qualquer ponto da história - seja por versão ou por data/hora.

### Endpoints de Snapshot

| Endpoint | Descrição |
|----------|-----------|
| `orderSnapshotByVersion` | Snapshot em uma versão específica |
| `orderSnapshotByTimestamp` | Snapshot em um momento específico |
| `orderSnapshotHistory` | Histórico completo de todas as versões |
| `orderEventHistory` | Lista de eventos raw |

### Exemplo: Buscar Snapshot por Versão

```graphql
query GetOrderAtVersion {
  orderSnapshotByVersion(orderId: 1001, version: 2) {
    order {
      orderId
      customerName
      totalAmount
      metadata {
        version
      }
    }
    version
    totalVersions
    snapshotTimestamp
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orderSnapshotByVersion": {
      "order": {
        "orderId": 1001,
        "customerName": "João Silva",
        "totalAmount": 200.00,
        "metadata": { "version": 2 }
      },
      "version": 2,
      "totalVersions": 5,
      "snapshotTimestamp": "2026-01-15T10:30:00Z"
    }
  }
}
```

### Exemplo: Buscar Snapshot por Data/Hora

```graphql
query GetOrderAtDate {
  orderSnapshotByTimestamp(
    orderId: 1001, 
    timestamp: "2026-01-15T10:00:00Z"
  ) {
    order {
      orderId
      totalAmount
    }
    version
    snapshotTimestamp
    requestedTimestamp
  }
}
```

### Exemplo: Ver Evolução Completa do Pedido

```graphql
query GetOrderEvolution {
  orderSnapshotHistory(orderId: 1001) {
    version
    eventType
    snapshotTimestamp
    order {
      totalAmount
      customerName
      shippingAddress {
        street
        city
      }
      payments {
        id
        amountPaid
      }
    }
  }
}
```

**Resposta (evolução do pedido):**
```json
{
  "data": {
    "orderSnapshotHistory": [
      {
        "version": 1,
        "eventType": "OrderCommand",
        "snapshotTimestamp": "2026-01-15T10:00:00Z",
        "order": {
          "totalAmount": 150.00,
          "customerName": "João Silva",
          "shippingAddress": {
            "street": "Rua A, 123",
            "city": "São Paulo"
          },
          "payments": []
        }
      },
      {
        "version": 2,
        "eventType": "OrderCommand", 
        "snapshotTimestamp": "2026-01-15T10:30:00Z",
        "order": {
          "totalAmount": 200.00,
          "customerName": "João Silva",
          "shippingAddress": {
            "street": "Rua B, 456",
            "city": "São Paulo"
          },
          "payments": []
        }
      },
      {
        "version": 3,
        "eventType": "PaymentApproved",
        "snapshotTimestamp": "2026-01-15T11:00:00Z",
        "order": {
          "totalAmount": 200.00,
          "customerName": "João Silva",
          "shippingAddress": {
            "street": "Rua B, 456",
            "city": "São Paulo"
          },
          "payments": [
            { "id": 1, "amountPaid": 200.00 }
          ]
        }
      }
    ]
  }
}
```

### Exemplo: Ver Lista de Eventos

```graphql
query GetEvents {
  orderEventHistory(orderId: 1001) {
    sequence
    eventType
    timestamp
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orderEventHistory": [
      { "sequence": 1, "eventType": "OrderCommand", "timestamp": "2026-01-15T10:00:00Z" },
      { "sequence": 2, "eventType": "OrderCommand", "timestamp": "2026-01-15T10:30:00Z" },
      { "sequence": 3, "eventType": "PaymentApproved", "timestamp": "2026-01-15T11:00:00Z" }
    ]
  }
}
```

### Casos de Uso

1. **Auditoria**: Ver o estado do pedido em qualquer momento do passado
2. **Debug**: Identificar quando e qual evento causou uma mudança
3. **Compliance**: Manter histórico completo para regulamentações
4. **Analytics**: Analisar padrões de mudança nos pedidos
5. **Rollback**: Visualizar estados anteriores para possível restauração

