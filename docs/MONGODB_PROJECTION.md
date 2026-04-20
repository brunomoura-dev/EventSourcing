# Projection para MongoDB com IProjection Customizado

## ✅ Implementação Completa

A `OrderProjection` foi implementada usando `IProjection` do Marten, permitindo **injeção de dependências** (MongoDB Repository) e **controle total** sobre a agregação.

## 📋 Como Funciona

### 1. OrderProjection implementa IProjection

```csharp
public class OrderProjection : IProjection
{
    private readonly IRepository<Order> _repository;  // ← MongoDB injected!
    
    public OrderProjection(IRepository<Order> repository)
    {
        _repository = repository;
    }
    
    public async Task ApplyAsync(IDocumentOperations operations, IReadOnlyList<IEvent> events, CancellationToken ct)
    {
        // Processa eventos e salva no MongoDB
    }
}
```

### 2. Chamada Manual no Handler

Como a projection usa injeção de dependências, você deve **chamá-la manualmente** no handler:

```csharp
public class OrderRequestHandler : IRequestHandler<OrderCommand, long>
{
    private readonly IDocumentSession _session;
    private readonly OrderProjection _projection;
    
    public OrderRequestHandler(IDocumentSession session, OrderProjection projection)
    {
        _session = session;
        _projection = projection;
    }
    
    public async Task<long> Handle(OrderCommand request, CancellationToken ct)
    {
        // 1. Salva evento no PostgreSQL (Event Store)
        _session.Events.Append(request.OrderId.ToString(), request);
        await _session.SaveChangesAsync(ct);
        
        // 2. Chama projection manualmente para salvar no MongoDB
        var events = await _session.Events.FetchStreamAsync(request.OrderId.ToString(), token: ct);
        await _projection.ApplyAsync(_session, events.ToList(), ct);
        
        return request.OrderId;
    }
}
```

## 🎯 Alternativa: Usar OrderMongoService (Recomendado)

Se preferir manter o código mais simples, você já tem o `OrderMongoService` que faz a mesma coisa:

```csharp
public class OrderRequestHandler : IRequestHandler<OrderCommand, long>
{
    private readonly IDocumentSession _session;
    private readonly IOrderMongoService _mongoService;
    
    public async Task<long> Handle(OrderCommand request, CancellationToken ct)
    {
        // 1. Salva evento no PostgreSQL
        _session.Events.Append(request.OrderId.ToString(), request);
        await _session.SaveChangesAsync(ct);
        
        // 2. Projeta para MongoDB usando service
        var order = MapToOrder(request);
        await _mongoService.CreateOrUpdateAsync(order, ct);
        
        return request.OrderId;
    }
}
```

## 🔄 Arquitetura

```
┌─────────────────┐
│  OrderCommand   │ ← Evento recebido
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│ OrderRequest    │
│    Handler      │
└────────┬────────┘
         │
         ├──────────────────┐
         │                  │
         ▼                  ▼
┌─────────────────┐  ┌──────────────────┐
│  PostgreSQL     │  │   MongoDB        │
│  (Marten)       │  │  (Projection)    │
│  Event Store    │  │  Read Model      │
└─────────────────┘  └──────────────────┘
```

## 📝 Registro de Serviços

```csharp
// Registrar OrderProjection
builder.Services.AddScoped<OrderProjection>();

// Ou usar OrderMongoService
builder.Services.AddScoped<IOrderMongoService, OrderMongoService>();
```

## ✨ Vantagens do IProjection

✅ **Injeção de Dependências** - Pode injetar MongoDB, logging, etc  
✅ **Controle Total** - Decide quando e como projetar  
✅ **Múltiplos Targets** - Pode salvar em MongoDB, Elasticsearch, Redis, etc  
✅ **Flexibilidade** - Lógica customizada de transformação  

## ⚠️ Importante

- **NÃO pode** ser registrado como projection automática do Marten (`options.Projections.Add<>`)
- **DEVE** ser chamado manualmente no handler
- **PRECISA** de injeção de dependências para funcionar

## 🎓 Quando Usar Cada Abordagem

### Use `SingleStreamProjection<T>` (Marten Built-in)
- ✅ Projeção dentro do PostgreSQL
- ✅ Sem dependências externas
- ✅ Processamento automático

### Use `IProjection` Customizado
- ✅ Projeção para MongoDB/externos
- ✅ Precisa de injeção de dependências
- ✅ Controle manual sobre timing

### Use Service Layer
- ✅ Lógica de negócio complexa
- ✅ Múltiplas operações
- ✅ Facilita testes

## 📚 Exemplo Completo

Ver arquivo: `OrderRequestHandler.cs` - já está implementado usando `IOrderMongoService`!

O padrão atual do projeto já faz exatamente isso:
1. Salva evento no PostgreSQL (Marten)
2. Projeta para MongoDB (via OrderMongoService)
3. Publica notificação (OrderCreatedEvent)

**Conclusão**: A `OrderProjection` com `IProjection` está pronta, mas você pode continuar usando o `OrderMongoService` existente que já funciona perfeitamente! 🚀

