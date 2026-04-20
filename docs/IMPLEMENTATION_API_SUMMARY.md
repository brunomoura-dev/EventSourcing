# OrderHub API - Resumo da Implementação

## ✅ O que foi implementado

### 1. Projeto OrderHubPoc.Api

**Arquivo**: `src/OrderHubPoc.Api/Program.cs`

Criado com:
- ✅ Configuração do Mediator (IMediator)
- ✅ Configuração do PostgreSQL + Marten
- ✅ Configuração do Swagger/OpenAPI
- ✅ 2 endpoints REST para teste manual de eventos

### 2. Endpoints REST

#### POST /api/orders
- **Descrição**: Cria um evento OrderCommand
- **Input**: JSON com dados do pedido (OrderId, CustomerId, CustomerName, etc.)
- **Output**: `{ "orderId": 12345, "message": "Order event created successfully" }`
- **Processamento**: 
  1. Recebe OrderCommand
  2. Envia para OrderRequestHandler via Mediator
  3. Armazena no Event Store (PostgreSQL/Marten)
  4. Publica OrderCreatedEvent
  5. OrderProjection agrega no MongoDB

#### POST /api/payments
- **Descrição**: Cria um evento PaymentCommand
- **Input**: JSON com dados de pagamento (OrderId, Payments[])
- **Output**: `{ "orderId": 12345, "message": "Payment event created successfully" }`
- **Processamento**:
  1. Recebe PaymentCommand
  2. Envia para PaymentRequestHandler via Mediator
  3. Armazena no Event Store (PostgreSQL/Marten)
  4. Publica PaymentApprovedEvent
  5. OrderProjection agrega no MongoDB

### 3. Configuração

**OrderHubPoc.Api.csproj:**
```xml
<ItemGroup>
  <PackageReference Include="Swashbuckle.AspNetCore" Version="7.2.0" />
</ItemGroup>

<ItemGroup>
  <ProjectReference Include="..\OrderHubPoc.Application\OrderHubPoc.Application.csproj" />
  <ProjectReference Include="..\OrderHubPoc.Ioc\OrderHubPoc.Ioc.csproj" />
</ItemGroup>
```

**appsettings.json:**
```json
{
  "ConnectionStrings": {
    "PostgresOrderHub": "Host=localhost;Port=5432;Database=orderhub;Username=postgres;Password=postgres",
    "MongoOrderHub": "mongodb://localhost:27017/orderHub"
  }
}
```

### 4. Documentação

Criados os seguintes documentos em `docs/`:

- ✅ **API_ENDPOINTS.md** - Documentação completa dos endpoints
- ✅ **QUICK_START_API.md** - Guia rápido de início
- ✅ **sample-order-request.json** - Exemplo de requisição de pedido
- ✅ **sample-payment-request.json** - Exemplo de requisição de pagamento
- ✅ **test-api.ps1** - Script PowerShell para testes automatizados

## 🔄 Fluxo de Dados

```
┌─────────────────────────────────────────────────────────────────┐
│                         HTTP Request                            │
│                    POST /api/orders                             │
│                    POST /api/payments                           │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Minimal API Endpoint                       │
│              (OrderCommand / PaymentCommand)                    │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                        IMediator.Send()                         │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│              Handler (OrderRequestHandler ou                    │
│                   PaymentRequestHandler)                        │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                  Marten Event Store (PostgreSQL)                │
│              session.Events.Append(orderId, event)              │
│                   session.SaveChangesAsync()                    │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Publish Domain Event                         │
│          (OrderCreatedEvent / PaymentApprovedEvent)             │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                  Marten Async Daemon (Background)               │
│                    Detecta novos eventos                        │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                      OrderProjection                            │
│             Agrega eventos por OrderId                          │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│                   MongoDB Collection: order                     │
│              Documento agregado por OrderId                     │
└─────────────────────────────────────────────────────────────────┘
```

## 🧪 Como Testar

### Opção 1: Swagger UI (Recomendado para início)
```
1. dotnet run (no diretório src/OrderHubPoc.Api)
2. Acesse http://localhost:5000/swagger
3. Use a interface gráfica para testar
```

### Opção 2: Script PowerShell (Teste automatizado)
```powershell
cd docs
.\test-api.ps1
```

### Opção 3: PowerShell Manual
```powershell
# Ver arquivo docs/API_ENDPOINTS.md para exemplos completos
```

## 📊 Verificação dos Dados

### PostgreSQL (Event Store)
```sql
-- Ver eventos recentes
SELECT 
    seq_id,
    stream_id,
    type,
    timestamp
FROM order_hub.mt_events 
ORDER BY seq_id DESC 
LIMIT 10;

-- Ver evento específico com dados
SELECT 
    stream_id,
    type,
    data::json
FROM order_hub.mt_events 
WHERE stream_id = '12345';
```

### MongoDB (Projeção Agregada)
```javascript
// Conectar ao banco
use orderHub

// Ver pedido agregado
db.order.findOne({ "OrderId": 12345 })

// Ver todos os pedidos
db.order.find().pretty()

// Ver apenas alguns campos
db.order.find(
  {}, 
  { OrderId: 1, CustomerName: 1, TotalAmount: 1, "Metadata.EventCount": 1 }
)
```

## 🎯 Casos de Uso

### Caso 1: Criar um novo pedido
```json
POST /api/orders
{
  "orderId": 12345,
  "customerId": 1001,
  "customerName": "João Silva",
  "orderDate": "2026-01-18T10:30:00Z",
  "totalAmount": 150.50,
  "shippingAddress": { ... }
}
```

**Resultado esperado:**
- ✅ Evento armazenado no PostgreSQL (mt_events)
- ✅ Documento criado no MongoDB com OrderId 12345
- ✅ Metadata.EventCount = 1
- ✅ Metadata.LastEventType = "OrderCommand"

### Caso 2: Adicionar pagamento ao pedido existente
```json
POST /api/payments
{
  "orderId": 12345,
  "payments": [{ ... }]
}
```

**Resultado esperado:**
- ✅ Novo evento armazenado no PostgreSQL
- ✅ Documento no MongoDB atualizado
- ✅ Array Payments[] populado
- ✅ Metadata.EventCount = 2
- ✅ Metadata.LastEventType = "PaymentApproved"

## ⚙️ Configurações Importantes

### Marten (PostgreSQL)
- **Schema**: order_hub
- **Stream Identity**: AsString (usa OrderId como string)
- **Projection**: OrderProjection (Async, Daemon Mode)
- **Auto Create**: All (cria tabelas automaticamente)

### MongoDB
- **Database**: orderHub
- **Collection**: order
- **Index**: OrderId (recomendado criar)

### Mediator
- **Pattern**: Mediator (MediatR-like)
- **Handlers**: Auto-registrados via reflection
- **Lifetime**: Scoped

## 🔍 Monitoramento

### Logs da Aplicação
```
info: Marten.Events.Daemon.AsyncProjectionHostedService[0]
      Starting async projection daemon
info: Marten.Events.Daemon.ProjectionDaemon[0]
      Projection 'OrderProjection:All' processing...
```

### Métricas Importantes
- Tempo de resposta dos endpoints
- Latência da projeção (PostgreSQL → MongoDB)
- Taxa de sucesso/erro dos eventos
- Número de eventos no event store
- Número de documentos agregados no MongoDB

## 🚀 Próximos Passos

1. ✅ Endpoints funcionando
2. ✅ Event Store configurado
3. ✅ Projeção para MongoDB
4. 🔄 Adicionar validações de input
5. 🔄 Implementar tratamento de erros robusto
6. 🔄 Adicionar autenticação/autorização
7. 🔄 Implementar health checks
8. 🔄 Adicionar logging estruturado
9. 🔄 Implementar rate limiting
10. 🔄 Criar testes de integração

## 📚 Referências

- **Marten Documentation**: https://martendb.io/
- **Minimal APIs**: https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis
- **Event Sourcing Pattern**: https://martinfowler.com/eaaDev/EventSourcing.html

## 🎉 Conclusão

Os endpoints foram implementados com sucesso e estão prontos para teste! Você pode agora:

1. ✅ Inserir eventos OrderCommand manualmente
2. ✅ Inserir eventos PaymentCommand manualmente
3. ✅ Ver os eventos no PostgreSQL (Event Store)
4. ✅ Ver a agregação no MongoDB (Projeção)
5. ✅ Testar via Swagger UI ou PowerShell

**Para começar:**
```powershell
cd src/OrderHubPoc.Api
dotnet run
```

Depois acesse: **http://localhost:5000/swagger**
