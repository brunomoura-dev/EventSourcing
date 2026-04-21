# GraphQL Endpoint - OrderHub API

## 📊 Endpoint GraphQL Configurado

A API OrderHubPoc.Api agora possui um endpoint **GraphQL** usando **HotChocolate** para consultar os pedidos agregados do MongoDB.

---

## 🌐 Acessar GraphQL

### Banana Cake Pop (GraphQL IDE)

**URL:** http://localhost:5000/graphql

O HotChocolate inclui automaticamente o **Banana Cake Pop**, uma IDE gráfica moderna para GraphQL.

Recursos:
- ✅ IntelliSense e autocompletar
- ✅ Explorador de schema
- ✅ Histórico de queries
- ✅ Documentação interativa

---

## 📝 Queries Disponíveis

### 1. Buscar todos os pedidos

```graphql
query GetAllOrders {
  orders {
    orderId
    customerId
    customerName
    totalAmount
    createdAt
    updatedAt
    shippingAddress {
      street
      city
      state
      zipCode
      country
    }
    payments {
      id
      paymentDate
      amountPaid
    }
    metadata {
      eventCount
      lastEventType
      lastEventTimestamp
    }
  }
}
```

### 2. Buscar pedido por ID

```graphql
query GetOrderById {
  orderById(orderId: 12345) {
    orderId
    customerId
    customerName
    totalAmount
    shippingAddress {
      street
      city
      state
      zipCode
      country
    }
    payments {
      id
      paymentDate
      amountPaid
    }
    metadata {
      eventCount
      lastEventType
    }
  }
}
```

### 3. Buscar pedidos por cliente

```graphql
query GetOrdersByCustomer {
  ordersByCustomer(customerId: 1001) {
    orderId
    customerName
    totalAmount
    createdAt
    payments {
      id
      amountPaid
    }
  }
}
```

### 4. Buscar pedidos por nome do cliente (busca parcial)

```graphql
query GetOrdersByCustomerName {
  ordersByCustomerName(customerName: "João") {
    orderId
    customerId
    customerName
    totalAmount
  }
}
```

### 5. Buscar pedidos por valor mínimo

```graphql
query GetOrdersByMinAmount {
  ordersByMinAmount(minAmount: 100.00) {
    orderId
    customerName
    totalAmount
    createdAt
  }
}
```

### 6. Buscar pedidos por cidade

```graphql
query GetOrdersByCity {
  ordersByCity(city: "São Paulo") {
    orderId
    customerName
    totalAmount
    shippingAddress {
      street
      city
      state
    }
  }
}
```

---

## 📄 Paginação

A API GraphQL suporta **paginação offset** nativa usando HotChocolate, permitindo navegar entre páginas e limitar a quantidade de resultados por página.

### Parâmetros de Paginação

| Parâmetro | Tipo | Descrição |
|-----------|------|-----------|
| `skip` | Int | Número de itens a pular (offset) |
| `take` | Int | Quantidade de itens por página (limit) |

### Configuração Padrão

- **Página padrão:** 10 itens
- **Máximo por página:** 50 itens
- **Contagem total:** Habilitada

### Estrutura da Resposta Paginada

```graphql
{
  items: [Order]       # Lista de itens da página atual
  pageInfo {
    hasNextPage        # Indica se há próxima página
    hasPreviousPage    # Indica se há página anterior
  }
  totalCount           # Total de registros (para calcular páginas)
}
```

### Exemplos de Queries com Paginação

#### 1. Primeira página (10 itens)

```graphql
query GetOrdersPage1 {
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

#### 2. Segunda página

```graphql
query GetOrdersPage2 {
  orders(skip: 10, take: 10) {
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

#### 3. Paginação com filtros (pedidos por cliente)

```graphql
query GetCustomerOrdersPaginated {
  ordersByCustomer(customerId: 1001, skip: 0, take: 5) {
    items {
      orderId
      customerName
      totalAmount
      createdAt
    }
    pageInfo {
      hasNextPage
      hasPreviousPage
    }
    totalCount
  }
}
```

#### 4. Paginação com busca por nome

```graphql
query GetOrdersByNamePaginated {
  ordersByCustomerName(customerName: "João", skip: 0, take: 10) {
    items {
      orderId
      customerId
      customerName
      totalAmount
    }
    totalCount
  }
}
```

#### 5. Paginação com valor mínimo

```graphql
query GetHighValueOrdersPaginated {
  ordersByMinAmount(minAmount: 500.00, skip: 0, take: 20) {
    items {
      orderId
      customerName
      totalAmount
    }
    pageInfo {
      hasNextPage
    }
    totalCount
  }
}
```

#### 6. Paginação por cidade

```graphql
query GetCityOrdersPaginated {
  ordersByCity(city: "São Paulo", skip: 0, take: 10) {
    items {
      orderId
      customerName
      shippingAddress {
        street
        city
        state
      }
    }
    totalCount
  }
}
```

### Calculando Páginas no Frontend

```javascript
// Exemplo de cálculo de páginas
const pageSize = 10;
const totalCount = response.data.orders.totalCount;
const totalPages = Math.ceil(totalCount / pageSize);
const currentPage = Math.floor(skip / pageSize) + 1;

console.log(`Página ${currentPage} de ${totalPages}`);
```

### Query com Variáveis (Recomendado)

```graphql
query GetOrdersPaginated($skip: Int, $take: Int) {
  orders(skip: $skip, take: $take) {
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

**Variables:**
```json
{
  "skip": 0,
  "take": 10
}
```

---

## 🎯 Exemplos Práticos

### Event Sourcing: Snapshots de Pedidos

Graças ao poder do Event Sourcing, é possível obter snapshots de pedidos baseado em qualquer ponto na história.

#### Buscar snapshot por versão

```graphql
query GetOrderAtVersion {
  orderSnapshotByVersion(orderId: 12345, version: 2) {
    order {
      orderId
      customerName
      totalAmount
      shippingAddress {
        street
        city
      }
      metadata {
        version
      }
    }
    version
    totalVersions
    snapshotTimestamp
    eventsApplied
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orderSnapshotByVersion": {
      "order": {
        "orderId": 12345,
        "customerName": "João Silva",
        "totalAmount": 150.50,
        "shippingAddress": {
          "street": "Rua das Flores, 123",
          "city": "São Paulo"
        },
        "metadata": {
          "version": 2
        }
      },
      "version": 2,
      "totalVersions": 5,
      "snapshotTimestamp": "2026-01-15T10:30:00Z",
      "eventsApplied": 2
    }
  }
}
```

#### Buscar snapshot por data/hora

```graphql
query GetOrderAtTimestamp {
  orderSnapshotByTimestamp(
    orderId: 12345, 
    timestamp: "2026-01-15T12:00:00Z"
  ) {
    order {
      orderId
      customerName
      totalAmount
      payments {
        id
        amountPaid
      }
    }
    version
    totalVersions
    snapshotTimestamp
    requestedTimestamp
  }
}
```

#### Buscar histórico completo de snapshots

```graphql
query GetOrderHistory {
  orderSnapshotHistory(orderId: 12345) {
    version
    eventType
    snapshotTimestamp
    order {
      totalAmount
      customerName
      metadata {
        version
      }
    }
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orderSnapshotHistory": [
      {
        "version": 1,
        "eventType": "OrderCommand",
        "snapshotTimestamp": "2026-01-15T10:00:00Z",
        "order": {
          "totalAmount": 100.00,
          "customerName": "João Silva",
          "metadata": { "version": 1 }
        }
      },
      {
        "version": 2,
        "eventType": "OrderCommand",
        "snapshotTimestamp": "2026-01-15T10:30:00Z",
        "order": {
          "totalAmount": 150.50,
          "customerName": "João Silva",
          "metadata": { "version": 2 }
        }
      },
      {
        "version": 3,
        "eventType": "PaymentApproved",
        "snapshotTimestamp": "2026-01-15T11:00:00Z",
        "order": {
          "totalAmount": 150.50,
          "customerName": "João Silva",
          "metadata": { "version": 3 }
        }
      }
    ]
  }
}
```

#### Buscar histórico de eventos (raw)

```graphql
query GetEventHistory {
  orderEventHistory(orderId: 12345) {
    sequence
    eventType
    timestamp
  }
}
```

---

### Exemplo 1: Pedidos completos com todos os campos

```graphql
{
  orders {
    orderId
    customerId
    customerName
    totalAmount
    createdAt
    updatedAt
    shippingAddress {
      street
      city
      state
      zipCode
      country
    }
    payments {
      id
      paymentDate
      amountPaid
    }
    metadata {
      eventCount
      lastEventType
      lastEventTimestamp
    }
  }
}
```

**Resposta esperada:**
```json
{
  "data": {
    "orders": [
      {
        "orderId": 12345,
        "customerId": 1001,
        "customerName": "João Silva",
        "totalAmount": 150.50,
        "createdAt": "2026-01-18T10:30:00Z",
        "updatedAt": "2026-01-18T11:00:00Z",
        "shippingAddress": {
          "street": "Rua das Flores, 123",
          "city": "São Paulo",
          "state": "SP",
          "zipCode": "01234-567",
          "country": "Brasil"
        },
        "payments": [
          {
            "id": 1,
            "paymentDate": "2026-01-18T11:00:00Z",
            "amountPaid": 0
          }
        ],
        "metadata": {
          "eventCount": 2,
          "lastEventType": "PaymentApproved",
          "lastEventTimestamp": "2026-01-18T11:00:00Z"
        }
      }
    ]
  }
}
```

### Exemplo 2: Buscar apenas campos específicos

```graphql
{
  orders {
    orderId
    customerName
    totalAmount
  }
}
```

**Resposta:**
```json
{
  "data": {
    "orders": [
      {
        "orderId": 12345,
        "customerName": "João Silva",
        "totalAmount": 150.50
      }
    ]
  }
}
```

### Exemplo 3: Query com variáveis

```graphql
query GetOrder($orderId: Long!) {
  orderById(orderId: $orderId) {
    orderId
    customerName
    totalAmount
    payments {
      id
      amountPaid
    }
  }
}
```

**Variables:**
```json
{
  "orderId": 12345
}
```

### Exemplo 4: Múltiplas queries em uma requisição

```graphql
{
  allOrders: orders {
    orderId
    customerName
  }
  
  specificOrder: orderById(orderId: 12345) {
    orderId
    customerName
    totalAmount
  }
  
  spOrders: ordersByCity(city: "São Paulo") {
    orderId
    customerName
  }
}
```

---

## 🔧 Configuração Técnica

### Pacotes Instalados

```xml
<PackageReference Include="HotChocolate.AspNetCore" Version="15.0.0" />
<PackageReference Include="HotChocolate.Data" Version="15.0.0" />
```

### Configuração no Program.cs

```csharp
// Add GraphQL
builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddType<OrderType>()
    .AddFiltering()
    .AddSorting()
    .AddProjections()
    .ModifyPagingOptions(opt =>
    {
        opt.DefaultPageSize = 10;
        opt.MaxPageSize = 50;
        opt.IncludeTotalCount = true;
    });

// Map GraphQL endpoint
app.MapGraphQL("/graphql");
```

### Arquivos Criados

```
src/OrderHubPoc.Api/
├── GraphQL/
│   ├── Query.cs              # Queries GraphQL
│   └── Types/
│       └── OrderType.cs      # Type definitions
```

---

## 📖 Schema GraphQL

### Tipo Order

```graphql
type Order {
  orderId: Long!
  customerId: Long!
  customerName: String!
  totalAmount: Decimal!
  shippingAddress: ShippingAddress
  payments: [Payment!]!
  metadata: Metadata!
  createdAt: DateTime!
  updatedAt: DateTime!
}

type ShippingAddress {
  street: String!
  city: String!
  state: String!
  zipCode: String!
  country: String!
}

type Payment {
  id: Long!
  amountPaid: Decimal!
  paymentDate: DateTime!
}

type Metadata {
  eventCount: Int!
  lastEventType: String!
  lastEventTimestamp: DateTime!
}
```

### Query Root

```graphql
type Query {
  # Queries com paginação (MongoDB)
  orders(skip: Int, take: Int): OrderCollectionSegment
  orderById(orderId: Long!): Order
  ordersByCustomer(customerId: Long!, skip: Int, take: Int): OrderCollectionSegment
  ordersByCustomerName(customerName: String!, skip: Int, take: Int): OrderCollectionSegment
  ordersByMinAmount(minAmount: Decimal!, skip: Int, take: Int): OrderCollectionSegment
  ordersByCity(city: String!, skip: Int, take: Int): OrderCollectionSegment
  
  # Event Sourcing Snapshots (PostgreSQL/Marten)
  orderSnapshotByVersion(orderId: Long!, version: Int!): OrderSnapshot
  orderSnapshotByTimestamp(orderId: Long!, timestamp: DateTime!): OrderSnapshot
  orderSnapshotHistory(orderId: Long!): [OrderSnapshot!]!
  orderEventHistory(orderId: Long!): [OrderEvent!]!
}

type OrderCollectionSegment {
  items: [Order!]
  pageInfo: CollectionSegmentInfo!
  totalCount: Int!
}

type CollectionSegmentInfo {
  hasNextPage: Boolean!
  hasPreviousPage: Boolean!
}

# Event Sourcing Types
type OrderSnapshot {
  order: Order!
  version: Int!
  totalVersions: Int!
  snapshotTimestamp: DateTime!
  requestedTimestamp: DateTime
  eventsApplied: Int!
  eventType: String
}

type OrderEvent {
  sequence: Int!
  eventType: String!
  timestamp: DateTime!
  data: JSON
}
```

---

## 🧪 Testando o GraphQL

### Usando Banana Cake Pop (Recomendado)

1. **Inicie a API**
   ```powershell
   cd src/OrderHubPoc.Api
   dotnet run
   ```

2. **Acesse o Banana Cake Pop**
   - URL: http://localhost:5000/graphql
   
3. **Explore o Schema**
   - Clique no botão "Schema" para ver toda a documentação
   
4. **Execute uma query**
   - Cole uma das queries de exemplo
   - Clique em "Run" (ou pressione Ctrl+Enter)

### Usando cURL

```bash
curl -X POST http://localhost:5000/graphql \
  -H "Content-Type: application/json" \
  -d '{
    "query": "{ orders { orderId customerName totalAmount } }"
  }'
```

### Usando PowerShell

```powershell
$query = @{
    query = @"
{
  orders {
    orderId
    customerName
    totalAmount
  }
}
"@
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5000/graphql" -Body $query -ContentType "application/json"
```

### Usando Postman

1. **Método:** POST
2. **URL:** http://localhost:5000/graphql
3. **Headers:** Content-Type: application/json
4. **Body (raw JSON):**
   ```json
   {
     "query": "{ orders { orderId customerName totalAmount } }"
   }
   ```

---

## 🔍 Explorando o Schema

### Introspecção

O GraphQL suporta introspecção. Você pode explorar o schema dinamicamente:

```graphql
{
  __schema {
    types {
      name
      description
    }
  }
}
```

### Documentação de um tipo específico

```graphql
{
  __type(name: "Order") {
    name
    description
    fields {
      name
      description
      type {
        name
      }
    }
  }
}
```

---

## 🚀 Integração com Aspire

O endpoint GraphQL está automaticamente disponível quando você executa via Aspire:

```powershell
cd dev/OrderHubPoc.Aspire
dotnet run
```

**URLs disponíveis:**
- REST API (Swagger): http://localhost:5000/swagger
- GraphQL (Banana Cake Pop): http://localhost:5000/graphql
- Aspire Dashboard: http://localhost:15000

---

## 🎯 Vantagens do GraphQL

### vs REST API

| Feature | REST | GraphQL |
|---------|------|---------|
| **Over-fetching** | ❌ Busca dados desnecessários | ✅ Busca apenas o que precisa |
| **Under-fetching** | ❌ Precisa de múltiplas requisições | ✅ Uma query busca tudo |
| **Versioning** | ❌ Precisa versionar endpoints | ✅ Schema evolui sem quebrar |
| **Documentação** | ⚠️ Precisa manter manualmente | ✅ Auto-documentado |
| **Tipo seguro** | ⚠️ Depende da implementação | ✅ Sistema de tipos forte |

### Casos de Uso Ideais

✅ **Mobile apps** - Reduz dados transferidos  
✅ **Dashboards** - Queries complexas em uma requisição  
✅ **Microservices** - Agrega dados de múltiplas fontes  
✅ **Real-time** - Subscriptions (pode ser adicionado)  

---

## 📊 Comparação: REST vs GraphQL

### REST API

**Buscar pedido e seus dados:**

```
GET /api/orders/12345          # Buscar pedido
GET /api/orders/12345/payments # Buscar pagamentos
GET /api/customers/1001        # Buscar cliente
```

3 requisições HTTP

### GraphQL

**Mesma operação:**

```graphql
{
  orderById(orderId: 12345) {
    orderId
    customerName
    totalAmount
    payments {
      id
      amountPaid
    }
  }
}
```

1 única requisição HTTP ✅

---

## 🔐 Próximos Passos (Futuro)

### Features que podem ser adicionadas:

1. **Mutations** - Criar/atualizar pedidos via GraphQL
2. **Subscriptions** - Real-time updates quando pedido muda
3. **Data Loaders** - Otimizar N+1 queries
4. **Autenticação** - JWT/OAuth com HotChocolate
5. **Autorização** - Controle de acesso por campo
6. ~~**Paginação** - Cursor-based pagination~~ ✅ Implementado (Offset-based)
7. **Filtros avançados** - Usando HotChocolate.Data.Filters
8. **Sorting** - Ordenação dinâmica

---

## 📚 Recursos Adicionais

### Documentação Oficial

- **HotChocolate**: https://chillicream.com/docs/hotchocolate
- **GraphQL**: https://graphql.org/learn/
- **Banana Cake Pop**: https://chillicream.com/products/bananacakepop

### Exemplos de Queries Avançadas

```graphql
# Buscar pedidos com filtros múltiplos
query ComplexQuery {
  spOrders: ordersByCity(city: "São Paulo") {
    orderId
    customerName
    totalAmount
  }
  
  highValueOrders: ordersByMinAmount(minAmount: 1000) {
    orderId
    totalAmount
  }
}
```

---

## ✅ Resumo

- ✅ Endpoint GraphQL configurado em `/graphql`
- ✅ Banana Cake Pop IDE disponível
- ✅ 6 queries para consultar pedidos do MongoDB
- ✅ Schema auto-documentado
- ✅ Suporte a filtros, sorting e projections
- ✅ **Paginação offset com `skip` e `take`**
- ✅ **Contagem total de registros (`totalCount`)**
- ✅ **Event Sourcing: Snapshots por versão**
- ✅ **Event Sourcing: Snapshots por data/hora**
- ✅ **Event Sourcing: Histórico completo de versões**
- ✅ Integrado com Aspire
- ✅ Documentação completa

**Para começar:**
```powershell
cd src/OrderHubPoc.Api
dotnet run
```

Depois acesse: **http://localhost:5000/graphql** 🚀
