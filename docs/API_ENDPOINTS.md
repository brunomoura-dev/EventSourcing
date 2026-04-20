# OrderHub API - Manual Event Testing Endpoints

Este documento descreve os endpoints criados no projeto **OrderHubPoc.Api** para inserção manual de eventos OrderCommand e PaymentCommand para fins de teste.

## Configuração

### Connection Strings

O projeto está configurado para usar as seguintes conexões (appsettings.json):

```json
{
  "ConnectionStrings": {
    "PostgresOrderHub": "Host=localhost;Port=5432;Database=orderhub;Username=postgres;Password=postgres",
    "MongoOrderHub": "mongodb://localhost:27017/orderHub"
  }
}
```

### Executar a API

```bash
cd src/OrderHubPoc.Api
dotnet run
```

A API estará disponível em: `http://localhost:5000` (ou a porta configurada)

## Swagger UI

Acesse a interface Swagger em desenvolvimento:
- URL: `http://localhost:5000/swagger`

## Endpoints Disponíveis

### 1. POST /api/orders - Criar Evento de Pedido

Cria um evento OrderCommand que será armazenado no event store do Marten e processado pela projeção no MongoDB.

**URL:** `POST /api/orders`

**Request Body:**
```json
{
  "orderId": 12345,
  "customerId": 1001,
  "customerName": "João Silva",
  "orderDate": "2026-01-18T10:30:00Z",
  "totalAmount": 150.50,
  "shippingAddress": {
    "street": "Rua das Flores, 123",
    "city": "São Paulo",
    "state": "SP",
    "zipCode": "01234-567",
    "country": "Brasil"
  }
}
```

**Response (200 OK):**
```json
{
  "orderId": 12345,
  "message": "Order event created successfully"
}
```

**Exemplo com cURL:**
```bash
curl -X POST "http://localhost:5000/api/orders" \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": 12345,
    "customerId": 1001,
    "customerName": "João Silva",
    "orderDate": "2026-01-18T10:30:00Z",
    "totalAmount": 150.50,
    "shippingAddress": {
      "street": "Rua das Flores, 123",
      "city": "São Paulo",
      "state": "SP",
      "zipCode": "01234-567",
      "country": "Brasil"
    }
  }'
```

**Exemplo com PowerShell:**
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

---

### 2. POST /api/payments - Criar Evento de Pagamento

Cria um evento PaymentCommand que será armazenado no event store do Marten e processado pela projeção no MongoDB.

**URL:** `POST /api/payments`

**Request Body:**
```json
{
  "orderId": 12345,
  "payments": [
    {
      "id": 1,
      "paymentDate": "2026-01-18T11:00:00Z",
      "amount": 150.50,
      "failureDate": "0001-01-01T00:00:00",
      "reason": "",
      "installments": 1,
      "paymentTypeId": 1,
      "paymentType": "Cartão de Crédito",
      "paymentStatus": "Approved"
    }
  ]
}
```

**Response (200 OK):**
```json
{
  "orderId": 12345,
  "message": "Payment event created successfully"
}
```

**Exemplo com cURL:**
```bash
curl -X POST "http://localhost:5000/api/payments" \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": 12345,
    "payments": [
      {
        "id": 1,
        "paymentDate": "2026-01-18T11:00:00Z",
        "amount": 150.50,
        "failureDate": "0001-01-01T00:00:00",
        "reason": "",
        "installments": 1,
        "paymentTypeId": 1,
        "paymentType": "Cartão de Crédito",
        "paymentStatus": "Approved"
      }
    ]
  }'
```

**Exemplo com PowerShell:**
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

---

## Fluxo de Processamento

### Quando um evento é criado via API:

1. **OrderCommand** ou **PaymentCommand** é recebido via POST
2. O evento é enviado ao **Mediator** (IMediator)
3. O **Handler** correspondente:
   - `OrderRequestHandler` processa OrderCommand
   - `PaymentRequestHandler` processa PaymentCommand
4. O evento é armazenado no **Event Store** (Marten/PostgreSQL)
5. A **Projection Assíncrona** (OrderProjection) agrega os eventos no **MongoDB**
6. Um evento de domínio é publicado:
   - `OrderCreatedEvent` para OrderCommand
   - `PaymentApprovedEvent` para PaymentCommand

### Verificação dos Dados

**PostgreSQL (Event Store):**
```sql
-- Ver eventos armazenados
SELECT * FROM order_hub.mt_events ORDER BY seq_id DESC;

-- Ver streams
SELECT * FROM order_hub.mt_streams;
```

**MongoDB (Projeção):**
```javascript
// Conectar ao MongoDB
use orderHub

// Ver os pedidos agregados
db.order.find().pretty()

// Ver um pedido específico
db.order.findOne({ "OrderId": 12345 })
```

---

## Cenário de Teste Completo

### Passo 1: Criar um pedido
```bash
POST /api/orders
{
  "orderId": 99999,
  "customerId": 5001,
  "customerName": "Maria Santos",
  "orderDate": "2026-01-18T14:00:00Z",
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

### Passo 2: Adicionar um pagamento ao pedido
```bash
POST /api/payments
{
  "orderId": 99999,
  "payments": [
    {
      "id": 101,
      "paymentDate": "2026-01-18T14:30:00Z",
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

### Passo 3: Verificar no MongoDB
```javascript
db.order.findOne({ "OrderId": 99999 })
```

**Resultado esperado:**
```json
{
  "_id": ObjectId("..."),
  "OrderId": 99999,
  "CustomerId": 5001,
  "CustomerName": "Maria Santos",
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
      "Id": 101,
      "PaymentDate": ISODate("2026-01-18T14:30:00Z"),
      "AmountPaid": 0
    }
  ],
  "Metadata": {
    "EventCount": 2,
    "LastEventType": "PaymentApproved",
    "LastEventTimestamp": ISODate("...")
  },
  "CreatedAt": ISODate("2026-01-18T14:00:00Z"),
  "UpdatedAt": ISODate("...")
}
```

---

## Troubleshooting

### Erro: Cannot connect to PostgreSQL
- Verifique se o PostgreSQL está rodando
- Confirme a string de conexão em appsettings.json
- Verifique as credenciais (usuário/senha)

### Erro: Cannot connect to MongoDB
- Verifique se o MongoDB está rodando
- Confirme a string de conexão em appsettings.json
- Porta padrão: 27017

### Eventos não aparecem no MongoDB
- Verifique os logs da aplicação
- Certifique-se de que o Async Daemon do Marten está rodando
- Verifique a tabela de eventos no PostgreSQL
- Confirme que a OrderProjection está registrada

### Swagger não aparece
- Certifique-se de estar em ambiente Development
- Verifique se o pacote Swashbuckle.AspNetCore está instalado
- Acesse: http://localhost:{porta}/swagger

---

## Estrutura do Projeto

```
OrderHubPoc.Api/
├── Program.cs              # Configuração dos endpoints e serviços
├── appsettings.json        # Configurações gerais
├── appsettings.Development.json
└── OrderHubPoc.Api.csproj  # Dependências do projeto
```

## Dependências

- **Swashbuckle.AspNetCore**: Para documentação Swagger/OpenAPI
- **OrderHubPoc.Application**: Handlers e comandos
- **OrderHubPoc.Ioc**: Configuração de dependências

---

## Notas

- Os endpoints são para **teste e desenvolvimento** apenas
- Em produção, os eventos normalmente viriam do Kafka
- A projeção é executada de forma **assíncrona** pelo Marten Async Daemon
- Certifique-se de que o OrderId seja único ou use IDs sequenciais para evitar conflitos
