# 🚀 Guia Rápido - Executando OrderHub com Aspire

## Iniciar Todo o Sistema

### Opção Recomendada: Usando Aspire (Tudo de uma vez)

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\dev\OrderHubPoc.Aspire"
dotnet run
```

✅ Isso irá iniciar **TODOS** os serviços automaticamente:

```
┌─────────────────────────────────────────────────────────┐
│               SERVIÇOS INICIADOS                        │
├─────────────────────────────────────────────────────────┤
│  ✓ Kafka 1                    (porta 9094)              │
│  ✓ Kafka 2                    (porta 9095)              │
│  ✓ PostgreSQL                 (porta 5432)              │
│  ✓ MongoDB                    (porta 27018)             │
│  ✓ Kafka Producer Simulator   (gerador de eventos)      │
│  ✓ OrderHub EventConsumer     (processador)             │
│  ✓ OrderHub API              ⭐ (portas 5000/5001)      │
└─────────────────────────────────────────────────────────┘
```

### Aspire Dashboard

Após executar `dotnet run`, você verá no console:

```
info: Aspire.Hosting.DistributedApplication[0]
      Aspire Dashboard running at: http://localhost:15000
```

**Acesse:** http://localhost:15000

No dashboard você pode:
- 📊 Ver status de todos os serviços
- 📝 Ver logs em tempo real
- 🔗 Acessar endpoints rapidamente
- 📈 Ver métricas e traces

---

## Acessar a API

### Swagger UI
**URL:** http://localhost:5000/swagger

Use a interface gráfica para:
1. Ver todos os endpoints disponíveis
2. Testar envio de OrderCommand
3. Testar envio de PaymentCommand

### Endpoints Diretos

**Raiz:**
```
GET http://localhost:5000/
```

**Criar Pedido:**
```
POST http://localhost:5000/api/orders
```

**Criar Pagamento:**
```
POST http://localhost:5000/api/payments
```

---

## Fluxo Completo de Teste

### 1️⃣ Iniciar o Aspire

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\dev\OrderHubPoc.Aspire"
dotnet run
```

Aguarde todos os serviços ficarem verdes no dashboard.

### 2️⃣ Acessar o Swagger

Abra no navegador: **http://localhost:5000/swagger**

### 3️⃣ Criar um Pedido (OrderCommand)

No Swagger UI:
1. Clique em **POST /api/orders**
2. Clique em **Try it out**
3. Edite o JSON:

```json
{
  "orderId": 12345,
  "customerId": 1001,
  "customerName": "João Silva - Teste Aspire",
  "orderDate": "2026-01-18T15:00:00Z",
  "totalAmount": 250.00,
  "shippingAddress": {
    "street": "Av. Paulista, 1000",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01310-100",
    "country": "Brasil"
  }
}
```

4. Clique em **Execute**

**Resposta esperada (200 OK):**
```json
{
  "orderId": 12345,
  "message": "Order event created successfully"
}
```

### 4️⃣ Adicionar Pagamento (PaymentCommand)

No Swagger UI:
1. Clique em **POST /api/payments**
2. Clique em **Try it out**
3. Edite o JSON (use o mesmo OrderId):

```json
{
  "orderId": 12345,
  "payments": [
    {
      "id": 1,
      "paymentDate": "2026-01-18T15:30:00Z",
      "amount": 250.00,
      "failureDate": "0001-01-01T00:00:00",
      "reason": "",
      "installments": 2,
      "paymentTypeId": 1,
      "paymentType": "Cartão de Crédito",
      "paymentStatus": "Approved"
    }
  ]
}
```

4. Clique em **Execute**

**Resposta esperada (200 OK):**
```json
{
  "orderId": 12345,
  "message": "Payment event created successfully"
}
```

### 5️⃣ Verificar no PostgreSQL (Event Store)

Usando um cliente PostgreSQL (pgAdmin, DBeaver, etc.):

```sql
-- Conectar em:
-- Host: localhost
-- Port: 5432
-- Database: order_hub
-- Username: root
-- Password: secret

-- Ver eventos do pedido
SELECT 
    seq_id,
    stream_id,
    type,
    timestamp,
    data::json
FROM order_hub.mt_events 
WHERE stream_id = '12345'
ORDER BY seq_id;
```

**Resultado esperado:**
```
seq_id | stream_id | type           | timestamp           | data
-------|-----------|----------------|---------------------|------
1      | 12345     | OrderCommand   | 2026-01-18 15:00:00 | {...}
2      | 12345     | PaymentCommand | 2026-01-18 15:30:00 | {...}
```

### 6️⃣ Verificar no MongoDB (Projeção)

Usando MongoDB Compass ou mongosh:

```javascript
// Conectar em: mongodb://admin:password@localhost:27018

// Selecionar banco
use OrderHub

// Ver o pedido agregado
db.order.findOne({ "OrderId": 12345 })
```

**Resultado esperado:**
```json
{
  "_id": ObjectId("..."),
  "OrderId": 12345,
  "CustomerId": 1001,
  "CustomerName": "João Silva - Teste Aspire",
  "TotalAmount": 250.00,
  "ShippingAddress": {
    "Street": "Av. Paulista, 1000",
    "City": "São Paulo",
    "State": "SP",
    "ZipCode": "01310-100",
    "Country": "Brasil"
  },
  "Payments": [
    {
      "Id": 1,
      "PaymentDate": ISODate("2026-01-18T15:30:00Z"),
      "AmountPaid": 0
    }
  ],
  "Metadata": {
    "EventCount": 2,
    "LastEventType": "PaymentApproved",
    "LastEventTimestamp": ISODate("2026-01-18T15:30:00Z")
  },
  "CreatedAt": ISODate("2026-01-18T15:00:00Z"),
  "UpdatedAt": ISODate("2026-01-18T15:30:00Z")
}
```

### 7️⃣ Monitorar no Aspire Dashboard

Acesse: **http://localhost:15000**

**Ver logs da API:**
1. Clique em **order-hub-api**
2. Vá para aba **Logs**
3. Veja as requisições sendo processadas

**Ver logs do Worker:**
1. Clique em **order-hub-worker**
2. Vá para aba **Logs**
3. Veja a projeção sendo executada

**Ver traces distribuídos:**
1. Clique na aba **Traces**
2. Veja o fluxo completo: API → Marten → Projection → MongoDB

---

## Testar com PowerShell

### Script Rápido

```powershell
# Criar pedido
$orderId = Get-Random -Minimum 10000 -Maximum 99999

$orderBody = @{
    orderId = $orderId
    customerId = 1001
    customerName = "Teste PowerShell"
    orderDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    totalAmount = 150.50
    shippingAddress = @{
        street = "Rua Teste, 123"
        city = "São Paulo"
        state = "SP"
        zipCode = "01234-567"
        country = "Brasil"
    }
} | ConvertTo-Json

Write-Host "Criando pedido $orderId..." -ForegroundColor Yellow
$result = Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/orders" -Body $orderBody -ContentType "application/json"
Write-Host "✓ Pedido criado: $($result | ConvertTo-Json)" -ForegroundColor Green

# Aguardar um pouco
Start-Sleep -Seconds 2

# Criar pagamento
$paymentBody = @{
    orderId = $orderId
    payments = @(
        @{
            id = 1
            paymentDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
            amount = 150.50
            failureDate = "0001-01-01T00:00:00"
            reason = ""
            installments = 1
            paymentTypeId = 1
            paymentType = "PIX"
            paymentStatus = "Approved"
        }
    )
} | ConvertTo-Json -Depth 3

Write-Host "Adicionando pagamento ao pedido $orderId..." -ForegroundColor Yellow
$result = Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/payments" -Body $paymentBody -ContentType "application/json"
Write-Host "✓ Pagamento criado: $($result | ConvertTo-Json)" -ForegroundColor Green

Write-Host ""
Write-Host "Para verificar no MongoDB:" -ForegroundColor Cyan
Write-Host "  db.order.findOne({ OrderId: $orderId })" -ForegroundColor Gray
```

### Usar o Script de Teste

```powershell
cd "D:\works\via\4 - Plataforma Pedidos\_pocs\docs"
.\test-api.ps1
```

---

## Comparação: Manual vs Kafka

### Via API (Manual) - Para Testes
```
Você → HTTP POST → API → Marten → Projection → MongoDB
                     ↓
                  Postgres
                Event Store
```

### Via Kafka (Automático) - Produção
```
Sistema → Kafka → EventConsumer → Marten → Projection → MongoDB
                                     ↓
                                 Postgres
                              Event Store
```

**Ambos compartilham:**
- ✅ Mesmo Event Store (PostgreSQL)
- ✅ Mesmas Projeções (OrderProjection)
- ✅ Mesmo banco MongoDB
- ✅ Mesma lógica de agregação

---

## Monitoramento em Tempo Real

### Aspire Dashboard (http://localhost:15000)

**Resources (Recursos):**
- Status de cada serviço (Running, Stopped, etc.)
- Endpoints disponíveis
- Links rápidos

**Logs:**
- Filtrar por serviço
- Buscar em logs
- Ver em tempo real

**Traces:**
- Rastreamento de requisições
- Latência de operações
- Dependências entre serviços

**Metrics:**
- CPU e memória
- Taxa de requisições
- Latência média

---

## Parar os Serviços

### Parar Aspire

No terminal onde executou `dotnet run`:
```
Ctrl + C
```

Isso irá parar **TODOS** os serviços automaticamente:
- ✓ Kafka 1 e 2
- ✓ PostgreSQL
- ✓ MongoDB
- ✓ API
- ✓ Worker
- ✓ Kafka Producer

---

## Troubleshooting Rápido

### Serviço não inicia
**Dashboard mostra erro vermelho**

1. Clique no serviço
2. Veja os logs
3. Procure por erros de conexão

### API não responde
**http://localhost:5000 não abre**

1. Verifique se está verde no dashboard
2. Veja os logs da API
3. Confirme que PostgreSQL está rodando

### Projeção não funciona
**MongoDB não é atualizado**

1. Veja logs do worker (order-hub-worker)
2. Confirme que há eventos no PostgreSQL
3. Aguarde alguns segundos (é assíncrono)

---

## 🎉 Pronto!

Agora você tem:
- ✅ Sistema completo rodando com Aspire
- ✅ API para testes manuais
- ✅ Event Consumer processando Kafka
- ✅ Dashboard para monitoramento
- ✅ Logs centralizados
- ✅ Traces distribuídos

**Comando único para iniciar tudo:**
```powershell
cd dev/OrderHubPoc.Aspire
dotnet run
```

**Acesse:**
- 🌐 API Swagger: http://localhost:5000/swagger
- 📊 Aspire Dashboard: http://localhost:15000

**Divirta-se testando!** 🚀
