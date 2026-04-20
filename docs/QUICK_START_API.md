# Quick Start Guide - OrderHub API

## Pré-requisitos

1. **.NET 10 SDK** instalado
2. **PostgreSQL** rodando (localhost:5432)
3. **MongoDB** rodando (localhost:27017)
4. **PowerShell** (para scripts de teste)

## Passo a Passo

### 1. Navegar até o projeto

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\src\OrderHubPoc.Api"
```

### 2. Restaurar dependências

```powershell
dotnet restore
```

### 3. Executar a API

```powershell
dotnet run
```

A API estará disponível em: `http://localhost:5000`

### 4. Acessar o Swagger

Abra o navegador em: **http://localhost:5000/swagger**

## Testando os Endpoints

### Opção 1: Usar o Swagger UI

1. Acesse `http://localhost:5000/swagger`
2. Expanda o endpoint desejado (Orders ou Payments)
3. Clique em "Try it out"
4. Edite o JSON de exemplo
5. Clique em "Execute"

### Opção 2: Usar o Script PowerShell

Execute o script de teste automático:

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\docs"
.\test-api.ps1
```

Este script irá:
- Criar um OrderId aleatório
- Enviar um OrderCommand
- Enviar um PaymentCommand
- Mostrar as próximas etapas de verificação

### Opção 3: Usar cURL ou PowerShell manualmente

**Criar um pedido:**

```powershell
$body = @{
    orderId = 12345
    customerId = 1001
    customerName = "João Silva"
    orderDate = "2026-01-18T10:30:00Z"
    totalAmount = 150.50
    shippingAddress = @{
        street = "Rua das Flores, 123"
        city = "São Paulo"
        state = "SP"
        zipCode = "01234-567"
        country = "Brasil"
    }
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/orders" -Body $body -ContentType "application/json"
```

**Criar um pagamento:**

```powershell
$body = @{
    orderId = 12345
    payments = @(
        @{
            id = 1
            paymentDate = "2026-01-18T11:00:00Z"
            amount = 150.50
            failureDate = "0001-01-01T00:00:00"
            reason = ""
            installments = 1
            paymentTypeId = 1
            paymentType = "Cartão de Crédito"
            paymentStatus = "Approved"
        }
    )
} | ConvertTo-Json -Depth 3

Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/payments" -Body $body -ContentType "application/json"
```

## Verificando os Resultados

### PostgreSQL (Event Store)

Conecte-se ao PostgreSQL e execute:

```sql
-- Ver todos os eventos
SELECT * FROM order_hub.mt_events ORDER BY seq_id DESC LIMIT 10;

-- Ver eventos de um pedido específico
SELECT * FROM order_hub.mt_events WHERE stream_id = '12345' ORDER BY seq_id;

-- Ver streams
SELECT * FROM order_hub.mt_streams;
```

### MongoDB (Projection)

Conecte-se ao MongoDB e execute:

```javascript
// Selecionar o banco
use orderHub

// Ver todos os pedidos
db.order.find().pretty()

// Ver um pedido específico
db.order.findOne({ "OrderId": 12345 })

// Contar pedidos
db.order.countDocuments()
```

## Estrutura de Resposta Esperada

### Após OrderCommand

**PostgreSQL mt_events:**
- Tipo: `OrderCommand`
- Stream: `12345`
- Data: JSON com dados do pedido

**MongoDB order collection:**
```json
{
  "OrderId": 12345,
  "CustomerId": 1001,
  "CustomerName": "João Silva",
  "TotalAmount": 150.50,
  "ShippingAddress": { ... },
  "Payments": [],
  "Metadata": {
    "EventCount": 1,
    "LastEventType": "OrderCommand",
    "LastEventTimestamp": "..."
  }
}
```

### Após PaymentCommand

**MongoDB order collection (atualizado):**
```json
{
  "OrderId": 12345,
  "CustomerId": 1001,
  "CustomerName": "João Silva",
  "TotalAmount": 150.50,
  "ShippingAddress": { ... },
  "Payments": [
    {
      "Id": 1,
      "PaymentDate": "2026-01-18T11:00:00Z",
      "AmountPaid": 0
    }
  ],
  "Metadata": {
    "EventCount": 2,
    "LastEventType": "PaymentApproved",
    "LastEventTimestamp": "..."
  }
}
```

## Troubleshooting

### API não inicia

**Erro: "Address already in use"**
- Outra aplicação está usando a porta 5000
- Solução: Altere a porta em `launchSettings.json` ou use `dotnet run --urls "http://localhost:5001"`

**Erro: "Cannot connect to PostgreSQL"**
- Verifique se o PostgreSQL está rodando
- Confirme a connection string em `appsettings.json`
- Teste a conexão: `psql -h localhost -U postgres`

**Erro: "Cannot connect to MongoDB"**
- Verifique se o MongoDB está rodando
- Teste a conexão: `mongo --host localhost:27017`

### Eventos não aparecem no MongoDB

1. **Verifique os logs da aplicação** - procure por erros da OrderProjection
2. **Confirme que os eventos estão no PostgreSQL:**
   ```sql
   SELECT count(*) FROM order_hub.mt_events;
   ```
3. **Verifique se o Async Daemon está rodando** - deve aparecer nos logs
4. **Aguarde alguns segundos** - a projeção é assíncrona

### Swagger não aparece

- Certifique-se de estar executando em modo Development
- Verifique se `ASPNETCORE_ENVIRONMENT=Development`
- Confirme que o pacote Swashbuckle.AspNetCore está instalado

## Arquivos de Referência

- **Documentação completa**: `docs/API_ENDPOINTS.md`
- **Exemplo de OrderCommand**: `docs/sample-order-request.json`
- **Exemplo de PaymentCommand**: `docs/sample-payment-request.json`
- **Script de teste**: `docs/test-api.ps1`

## Próximos Passos

1. ✅ Endpoints criados e funcionando
2. ✅ Integração com Marten (Event Store)
3. ✅ Projeção para MongoDB (OrderProjection)
4. 🔄 Testar com dados reais
5. 🔄 Monitorar performance da projeção
6. 🔄 Adicionar validações nos endpoints
7. 🔄 Implementar tratamento de erros mais robusto

## Suporte

Para mais informações, consulte:
- `docs/API_ENDPOINTS.md` - Documentação detalhada dos endpoints
- `docs/MONGODB_PROJECTION.md` - Documentação sobre projeções
- `docs/EVENT_AGGREGATION.md` - Documentação sobre agregação de eventos
