# Implementação de Agregação de Eventos - Resumo

## O que foi implementado

### 1. Modelo de Domínio Atualizado
**Arquivo**: `src/OrderHub.Domain/Model/Order.cs`

Atualizado de `record` para `class` para suportar agregação mutável do Marten, incluindo:
- Todas as propriedades do `OrderCommand`
- `ShippingAddress` completo
- Campos de controle: `Version` e `LastUpdated`

### 2. Projection para Agregação
**Arquivo**: `src/OrderHubPoc.Application/Handlers/Order/OrderProjection.cs`

Implementado `SingleStreamProjection<Order, long>` com:
- **Método `Create`**: Cria novo registro Order quando primeiro evento chega
- **Método `Apply`**: Atualiza Order existente com eventos subsequentes
- Controle automático de versão e timestamp

### 3. Configuração do Marten
**Arquivo**: `src/OrderHubPoc.Ioc/Extensions/PostgresExtension.cs`

Registrado a projection como **Inline**:
```csharp
options.Projections.Add<OrderProjection>(ProjectionLifecycle.Inline);
```

Isto significa que a agregação acontece **sincronamente** na mesma transação do evento.

### 4. Query Handler
**Arquivo**: `src/OrderHubPoc.Application/Handlers/Order/OrderQueryHandler.cs`

Criado handler com métodos para consultar dados agregados:
- `GetOrderByIdAsync()` - Buscar Order por ID
- `GetAllOrdersAsync()` - Buscar todos os Orders
- `GetOrdersByCustomerAsync()` - Buscar por cliente
- `GetOrdersByDateRangeAsync()` - Buscar por período
- `GetOrdersByMinAmountAsync()` - Buscar por valor mínimo
- `GetOrderEventHistoryAsync()` - Buscar histórico de eventos
- `GetOrderWithHistoryAsync()` - Buscar Order + histórico completo

## Como Funciona

### Fluxo de Eventos → Agregação

1. **Evento Recebido**: `OrderCommand` com OrderId=123
2. **Armazenamento**: Evento salvo no stream "123" na tabela `mt_events`
3. **Projection Inline**: Automaticamente executa:
   - Se é primeiro evento → `Create()` → Cria registro na tabela `mt_doc_order`
   - Se já existe → `Apply()` → Atualiza registro existente
4. **Resultado**: Order agregado disponível para consulta imediata

### Exemplo de Uso

```csharp
// No handler de comandos (já existe)
public async Task<long> Handle(OrderCommand request, CancellationToken ct)
{
    // Salva evento (projection executa automaticamente)
    session.Events.Append(request.OrderId.ToString(), request);
    await session.SaveChangesAsync(ct);
    return request.OrderId;
}

// Para consultar (novo)
public async Task<Order?> GetOrder(long orderId)
{
    var queryHandler = new OrderQueryHandler(session);
    return await queryHandler.GetOrderByIdAsync(orderId);
}
```

## Estrutura no PostgreSQL

O Marten cria automaticamente no schema `order_hub`:

1. **`mt_events`**: Tabela de eventos (event store)
   - Armazena todos os `OrderCommand`
   - Imutável, append-only
   - Auditoria completa

2. **`mt_streams`**: Tabela de streams
   - Gerencia streams de eventos por OrderId
   - Metadados e versionamento

3. **`mt_doc_order`**: Tabela de agregados (projection)
   - Armazena Orders agregados
   - Otimizado para leitura
   - Atualizado automaticamente pela projection

## Vantagens da Implementação

✅ **Event Sourcing Completo**: Todos os eventos preservados
✅ **CQRS Pattern**: Separação entre comandos (events) e consultas (aggregates)
✅ **Performance**: Consultas rápidas nos dados agregados
✅ **Auditoria**: Histórico completo rastreável
✅ **Versionamento**: Controle automático de versões
✅ **Consistência**: Projection inline garante consistência transacional
✅ **Flexibilidade**: Fácil adicionar novos tipos de eventos e projections

## Próximos Passos Opcionais

### 1. Adicionar Índices para Performance
```csharp
options.Schema.For<Order>()
    .Index(x => x.CustomerId)
    .Index(x => x.OrderDate);
```

### 2. Adicionar Outros Eventos
```csharp
// Exemplo: OrderCancelled, OrderShipped, etc.
public OrderHub.Domain.Model.Order Apply(OrderCancelled @event, Order current)
{
    current.Status = OrderStatus.Cancelled;
    current.Version++;
    return current;
}
```

### 3. Criar API Endpoints
```csharp
app.MapGet("/api/orders/{id}", async (long id, OrderQueryHandler handler) =>
{
    var order = await handler.GetOrderByIdAsync(id);
    return order is not null ? Results.Ok(order) : Results.NotFound();
});
```

### 4. Sincronização com MongoDB (se necessário)
Se precisar também no MongoDB para analytics:
```csharp
public class OrderToMongoSyncHandler : INotificationHandler<OrderCreatedEvent>
{
    private readonly IMongoDatabase _mongoDb;
    
    public async Task Handle(OrderCreatedEvent notification, CancellationToken ct)
    {
        var collection = _mongoDb.GetCollection<Order>("orders");
        // Sincronizar com MongoDB
    }
}
```

## Documentação Adicional

Consulte: `docs/EVENT_AGGREGATION.md` para informações detalhadas sobre:
- Tipos de Projection Lifecycle
- Exemplos de consultas
- Padrões CQRS e Event Sourcing
- Estrutura do banco de dados

## Testes

Para testar a agregação:

1. Envie um `OrderCommand` com OrderId=1
2. Consulte o Order agregado: `GetOrderByIdAsync(1)`
3. Envie outro `OrderCommand` com OrderId=1 (atualizando dados)
4. Consulte novamente - verá Version=2 e dados atualizados
5. Consulte o histórico: `GetOrderEventHistoryAsync(1)` - verá ambos eventos

## Build Status

✅ Todos os projetos compilam sem erros
✅ Projection configurada e registrada
✅ Query handlers implementados
✅ Documentação completa

