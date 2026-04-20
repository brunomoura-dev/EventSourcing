# Agregação de Eventos com Marten - Implementação Completa ✅

## 📋 Resumo

Este projeto implementa **Event Sourcing** com **Agregação Automática** usando **Marten Projections**. Os eventos `OrderCommand` são armazenados no PostgreSQL e automaticamente agregados em registros únicos por `OrderId`.

## 🎯 O que foi implementado

### ✅ Arquivos Modificados

1. **`src/OrderHub.Domain/Model/Order.cs`**
   - Atualizado para classe mutável com todas as propriedades
   - Adicionado controle de versão (`Version`) e timestamp (`LastUpdated`)

2. **`src/OrderHubPoc.Application/Handlers/Order/OrderProjection.cs`**
   - Implementado `SingleStreamProjection<Order, long>`
   - Método `Create()`: Cria novo Order do primeiro evento
   - Método `Apply()`: Atualiza Order com eventos subsequentes

3. **`src/OrderHubPoc.Ioc/Extensions/PostgresExtension.cs`**
   - Registrada projection como Inline (execução síncrona)

### ✅ Novos Arquivos Criados

4. **`src/OrderHubPoc.Application/Handlers/Order/OrderQueryHandler.cs`**
   - Handler completo para consultar dados agregados
   - 7 métodos de consulta diferentes
   - Suporte a consulta de histórico de eventos

5. **`docs/EVENT_AGGREGATION.md`**
   - Documentação completa sobre projections
   - Explicação de Event Sourcing e CQRS
   - Estrutura do banco de dados

6. **`docs/USAGE_EXAMPLES.md`**
   - Exemplos práticos de uso
   - Cenários reais com JSON
   - Integração com API
   - Troubleshooting

7. **`docs/IMPLEMENTATION_SUMMARY.md`**
   - Resumo da implementação
   - Fluxo de eventos
   - Próximos passos

## 🚀 Como Funciona

### Fluxo de Eventos → Agregação

```
OrderCommand (Event) → Marten Event Store → Projection → Order (Aggregate)
      ↓                       ↓                  ↓              ↓
   Kafka/API         mt_events (PG)        Inline Exec    mt_doc_order
```

**Exemplo:**

1. **Evento 1**: OrderId=1 → **Cria** Order com Version=1
2. **Evento 2**: OrderId=1 → **Atualiza** Order para Version=2
3. **Consulta**: `GetOrderByIdAsync(1)` → Retorna Order agregado (Version=2)

## 📊 Estrutura no PostgreSQL

| Tabela | Propósito | Tipo |
|--------|-----------|------|
| `mt_events` | Event Store (todos os eventos) | Imutável |
| `mt_streams` | Gerenciamento de streams | Metadata |
| `mt_doc_order` | Orders agregados | Mutável (Projection) |

## 💻 Exemplos de Uso

### Consultar Order por ID

```csharp
var queryHandler = new OrderQueryHandler(session);
var order = await queryHandler.GetOrderByIdAsync(1001);

Console.WriteLine($"Order #{order.Id}");
Console.WriteLine($"Cliente: {order.CustomerName}");
Console.WriteLine($"Total: R$ {order.TotalAmount:N2}");
Console.WriteLine($"Versão: {order.Version}");
```

### Consultar com Histórico Completo

```csharp
var (order, events) = await queryHandler.GetOrderWithHistoryAsync(1001);

Console.WriteLine($"Estado Atual: Version {order.Version}");
Console.WriteLine($"Histórico: {events.Count} eventos");

foreach (var evt in events)
{
    Console.WriteLine($"  - Total: R$ {evt.TotalAmount:N2}");
}
```

### Relatórios

```csharp
// Orders acima de R$ 1000
var highValue = await queryHandler.GetOrdersByMinAmountAsync(1000m);

// Orders do cliente
var customerOrders = await queryHandler.GetOrdersByCustomerAsync(customerId);

// Orders do período
var monthly = await queryHandler.GetOrdersByDateRangeAsync(start, end);
```

## 🔧 Configuração

A projection está configurada como **Inline**, o que garante:

✅ **Consistência Transacional**: Agregação síncrona com o evento  
✅ **Disponibilidade Imediata**: Dados agregados prontos após salvar  
✅ **Simplicidade**: Sem necessidade de daemon assíncrono  

```csharp
options.Projections.Add<OrderProjection>(ProjectionLifecycle.Inline);
```

## 📈 Benefícios

| Benefício | Descrição |
|-----------|-----------|
| 🎯 **Event Sourcing** | Histórico completo de mudanças |
| ⚡ **Performance** | Consultas rápidas em dados agregados |
| 🔍 **Auditoria** | Rastreamento total via event store |
| 📊 **CQRS** | Separação Commands/Queries |
| 🔄 **Versionamento** | Controle automático de versões |
| 🛡️ **Consistência** | Projection inline garante integridade |

## 🧪 Testes

### Teste Rápido

1. Execute a aplicação
2. Envie um `OrderCommand` com OrderId=1
3. Consulte: `GET /api/orders/1` → Verá Order com Version=1
4. Envie outro `OrderCommand` com OrderId=1
5. Consulte novamente → Verá Order com Version=2

### Verificar Event Store

```csharp
// Ver todos os eventos do stream
var events = await queryHandler.GetOrderEventHistoryAsync(1);
Console.WriteLine($"Total de eventos: {events.Count}");
```

## 📚 Documentação Detalhada

- **[EVENT_AGGREGATION.md](./docs/EVENT_AGGREGATION.md)**: Conceitos e arquitetura
- **[USAGE_EXAMPLES.md](./docs/USAGE_EXAMPLES.md)**: Exemplos práticos e API
- **[IMPLEMENTATION_SUMMARY.md](./docs/IMPLEMENTATION_SUMMARY.md)**: Resumo técnico

## 🎓 Conceitos Utilizados

- **Event Sourcing**: Armazenamento de eventos como fonte da verdade
- **CQRS**: Separação entre Commands (write) e Queries (read)
- **Projection**: Agregação de eventos em modelo de leitura
- **Stream**: Sequência de eventos por agregado (OrderId)

## 🔄 Próximos Passos Sugeridos

1. **Adicionar índices** para otimizar consultas frequentes
2. **Implementar outros eventos** (OrderCancelled, OrderShipped, etc.)
3. **Criar API REST** usando os QueryHandlers
4. **Adicionar testes unitários** para projections
5. **Sincronizar com MongoDB** (se necessário para analytics)

## ✅ Status

- [x] Modelo de domínio atualizado
- [x] Projection implementada e registrada
- [x] Query handlers criados
- [x] Documentação completa
- [x] Build sem erros
- [x] Exemplos de uso documentados

## 🤝 Como Usar

### 1. Salvar Eventos (já implementado)

```csharp
// OrderRequestHandler.cs
session.Events.Append(request.OrderId.ToString(), request);
await session.SaveChangesAsync(cancellationToken);
// ✅ Projection executa automaticamente aqui
```

### 2. Consultar Agregados (novo)

```csharp
var queryHandler = new OrderQueryHandler(session);

// Por ID
var order = await queryHandler.GetOrderByIdAsync(orderId);

// Por cliente
var orders = await queryHandler.GetOrdersByCustomerAsync(customerId);

// Com histórico
var (order, events) = await queryHandler.GetOrderWithHistoryAsync(orderId);
```

## 🐛 Troubleshooting

**Problema**: Order não aparece após salvar evento  
**Solução**: Verificar se projection está registrada em `PostgresExtension.cs`

**Problema**: Dados não persistem  
**Solução**: Garantir que `SaveChangesAsync()` está sendo chamado

**Problema**: Version não incrementa  
**Solução**: Verificar se `Apply()` incrementa `current.Version++`

## 📞 Suporte

Consulte a documentação em `docs/` para informações detalhadas sobre:
- Arquitetura e conceitos
- Exemplos de código
- Integração com APIs
- Performance e otimização

---

**Implementação Concluída!** ✨

Todos os eventos `OrderCommand` agora são automaticamente agregados em registros únicos por `OrderId` no PostgreSQL usando Marten Projections.

