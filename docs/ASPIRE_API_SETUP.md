# OrderHub API - Configuração Aspire

## ✅ API Adicionada ao Aspire

A API OrderHubPoc.Api foi adicionada ao Aspire AppHost e agora será iniciada automaticamente junto com os outros serviços.

## 🔧 Configuração Aplicada

### Projeto Aspire AppHost

**Arquivo**: `dev/OrderHubPoc.Aspire/OrderHubPoc.Aspire.csproj`

Adicionada a referência do projeto:
```xml
<ItemGroup>
  <ProjectReference Include="..\..\src\OrderHubPoc.EventConsumer\OrderHubPoc.EventConsumer.csproj" />
  <ProjectReference Include="..\..\src\OrderHubPoc.Api\OrderHubPoc.Api.csproj" />
</ItemGroup>
```

### AppHost.cs

**Arquivo**: `dev/OrderHubPoc.Aspire/AppHost.cs`

Configuração adicionada:
```csharp
// API for manual event testing
var api = builder.AddProject<OrderHubPoc_Api>("order-hub-api")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("ConnectionStrings__PostgresOrderHub", connectionStringPostgresOrderHub)
    .WithEnvironment("ConnectionStrings__MongoOrderHub", mongoDbName.Resource.ConnectionStringExpression)
    .WithReference(mongoDbName)
    .WithReference(postgres)
    .WaitFor(postgres)
    .WaitFor(mongo)
    .WithHttpEndpoint(port: 5000, name: "http")
    .WithHttpsEndpoint(port: 5001, name: "https");
```

## 🎯 Recursos Configurados

### Connection Strings
- **PostgreSQL**: `Host=localhost;Port=5432;Username=root;Password=secret;Database=order_hub`
- **MongoDB**: Injetado automaticamente pelo Aspire via `mongoDbName.Resource.ConnectionStringExpression`

### Endpoints HTTP
- **HTTP**: `http://localhost:5000`
- **HTTPS**: `https://localhost:5001`
- **Swagger**: `http://localhost:5000/swagger`

### Dependências
A API aguarda os seguintes serviços estarem prontos antes de iniciar:
- ✅ PostgreSQL (`postgres`)
- ✅ MongoDB (`mongo`)

### Variáveis de Ambiente
- `ASPNETCORE_ENVIRONMENT=Development`
- `ConnectionStrings__PostgresOrderHub` (Configurado automaticamente)
- `ConnectionStrings__MongoOrderHub` (Configurado automaticamente)

## 🚀 Como Executar

### Iniciar todos os serviços via Aspire

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\dev\OrderHubPoc.Aspire"
dotnet run
```

Isso iniciará automaticamente:
1. 🟢 **Kafka 1** (porta 9094)
2. 🟢 **Kafka 2** (porta 9095)
3. 🟢 **PostgreSQL** (porta 5432)
4. 🟢 **MongoDB** (porta 27018)
5. 🟢 **Kafka Producer Simulator** (KafkaSimulator)
6. 🟢 **OrderHub Worker** (EventConsumer)
7. 🟢 **OrderHub API** ⭐ (portas 5000/5001)

### Acessar o Aspire Dashboard

Ao executar `dotnet run`, o Aspire mostrará no console a URL do dashboard:

```
info: Aspire.Hosting.DistributedApplication[0]
      Aspire Dashboard running at: http://localhost:15000
```

Acesse o dashboard para:
- ✅ Ver status de todos os serviços
- ✅ Ver logs em tempo real
- ✅ Ver métricas e traces
- ✅ Acessar endpoints rapidamente

## 📊 Ordem de Inicialização

```
1. PostgreSQL (postgres)
   └─> Espera: Nenhum
       
2. MongoDB (mongo)
   └─> Espera: Nenhum
       
3. Kafka 1 (kafka)
   └─> Espera: Nenhum
       
4. Kafka 2 (kafka2)
   └─> Espera: Nenhum
       
5. Kafka Producer Simulator
   └─> Espera: Kafka 1, Kafka 2
       
6. OrderHub Worker (EventConsumer)
   └─> Espera: Kafka 1, Kafka 2, PostgreSQL, MongoDB, Kafka Producer
       
7. OrderHub API ⭐ (NOVO)
   └─> Espera: PostgreSQL, MongoDB
```

## 🔍 Verificação

### 1. Verificar se a API está rodando

Acesse o Aspire Dashboard e procure por **"order-hub-api"** na lista de recursos.

Ou acesse diretamente:
- **Swagger UI**: http://localhost:5000/swagger
- **Health Check**: http://localhost:5000/

### 2. Verificar logs da API

No Aspire Dashboard:
1. Clique em **"order-hub-api"**
2. Vá para a aba **"Logs"**
3. Você deve ver algo como:

```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:5001
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
```

### 3. Testar os endpoints

```powershell
# Testar endpoint raiz
Invoke-RestMethod -Uri "http://localhost:5000/"

# Testar criação de pedido
$body = @{
    orderId = 99999
    customerId = 1001
    customerName = "Teste Aspire"
    orderDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    totalAmount = 150.50
    shippingAddress = @{
        street = "Rua Teste"
        city = "São Paulo"
        state = "SP"
        zipCode = "01234-567"
        country = "Brasil"
    }
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/orders" -Body $body -ContentType "application/json"
```

## 🎨 Aspire Dashboard

O Aspire Dashboard oferece:

### Recursos (Resources)
- Lista todos os serviços e seus status
- Mostra endpoints disponíveis
- Links rápidos para acessar serviços

### Logs
- Logs em tempo real de todos os serviços
- Filtros por serviço
- Busca em logs

### Traces (Distributed Tracing)
- Rastreamento de requisições entre serviços
- Visualização de dependências
- Performance de operações

### Métricas
- CPU, memória, requisições
- Gráficos em tempo real
- Dashboard personalizado

## 🔗 Integração com Event Consumer

A API e o EventConsumer compartilham:
- ✅ Mesma base de dados PostgreSQL (Event Store)
- ✅ Mesmo banco MongoDB (Projeções)
- ✅ Mesmas configurações de conexão

**Fluxo integrado:**

```
┌────────────────────────────────────────────────────────────┐
│                 Manual via API                             │
│    POST /api/orders  |  POST /api/payments                 │
└────────────────┬───────────────────────────────────────────┘
                 │
                 ▼
         ┌───────────────┐
         │  Marten Event │
         │  Store (PG)   │
         └───────┬───────┘
                 │
                 ▼
         ┌───────────────┐
         │ OrderProjection│
         │   (Async)      │
         └───────┬───────┘
                 │
                 ▼
         ┌───────────────┐
         │   MongoDB     │
         │  (Agregação)  │
         └───────────────┘
                 ▲
                 │
┌────────────────┴───────────────────────────────────────────┐
│            Automático via Kafka                            │
│      EventConsumer processa eventos de Kafka               │
└────────────────────────────────────────────────────────────┘
```

Agora você tem **duas formas** de inserir eventos:
1. **Manual**: Via endpoints REST da API (para testes)
2. **Automático**: Via Kafka (fluxo normal de produção)

Ambos compartilham o mesmo Event Store e as mesmas Projeções!

## 🛠️ Troubleshooting

### API não inicia

**Problema**: API não aparece no Aspire Dashboard

**Solução**:
```powershell
# Rebuild do projeto
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\dev\OrderHubPoc.Aspire"
dotnet clean
dotnet build
dotnet run
```

### Porta já em uso

**Problema**: `Address already in use (port 5000)`

**Solução**: Altere a porta no AppHost.cs:
```csharp
.WithHttpEndpoint(port: 5002, name: "http")  // Mudou para 5002
```

### Connection String não funciona

**Problema**: API não conecta ao PostgreSQL ou MongoDB

**Solução**: Verifique se os containers estão rodando no Aspire Dashboard

### Swagger não aparece

**Problema**: http://localhost:5000/swagger não carrega

**Solução**: Confirme que `ASPNETCORE_ENVIRONMENT=Development` está configurado no AppHost.cs

## 📋 Resumo das Mudanças

### Arquivos Modificados

1. ✅ `dev/OrderHubPoc.Aspire/OrderHubPoc.Aspire.csproj`
   - Adicionada referência ao projeto OrderHubPoc.Api

2. ✅ `dev/OrderHubPoc.Aspire/AppHost.cs`
   - Adicionada configuração completa da API
   - Connection strings configuradas
   - Endpoints HTTP/HTTPS configurados
   - Dependências (WaitFor) configuradas

### O que foi configurado

- ✅ Projeto API referenciado no Aspire
- ✅ Connection String PostgreSQL (compartilhada)
- ✅ Connection String MongoDB (compartilhada via Aspire)
- ✅ Endpoints HTTP (5000) e HTTPS (5001)
- ✅ Dependências de inicialização (PostgreSQL e MongoDB)
- ✅ Ambiente Development (para habilitar Swagger)

## 🎉 Resultado

Agora ao executar:
```powershell
cd dev/OrderHubPoc.Aspire
dotnet run
```

Você terá:
- 🎯 Todos os serviços iniciados automaticamente
- 🎯 API disponível em http://localhost:5000
- 🎯 Swagger disponível em http://localhost:5000/swagger
- 🎯 Connection strings configuradas automaticamente
- 🎯 Dashboard do Aspire para monitoramento
- 🎯 Logs centralizados
- 🎯 Traces distribuídos

**Tudo pronto para desenvolvimento e testes!** 🚀
