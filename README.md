# 🛒 OrderHub PoC - Plataforma de Pedidos

Proof of Concept (PoC) de uma plataforma de gestão de pedidos utilizando **Event Sourcing**, **CQRS** e arquitetura orientada a eventos.

## 📋 Sobre o Projeto

O OrderHub é uma aplicação distribuída que demonstra padrões modernos de arquitetura para processamento de pedidos em alta escala:

- **Ingestão de eventos** via Kafka (pedidos e pagamentos)
- **Event Sourcing** com Marten/PostgreSQL para histórico completo
- **Projeções** em MongoDB para leitura otimizada
- **API GraphQL** para consultas flexíveis com paginação
- **Snapshots temporais** para visualizar estado do pedido em qualquer momento
- **Observabilidade completa** com OpenTelemetry

## 🏗️ Arquitetura

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│   Kafka Topics  │────▶│  EventConsumer  │────▶│   PostgreSQL    │
│  (order_events  │     │    (Worker)     │     │  (Event Store)  │
│  payment_events)│     └────────┬────────┘     └─────────────────┘
└─────────────────┘              │
                                 │ Projection
                                 ▼
                          ┌─────────────────┐
                          │    MongoDB      │
                          │  (Read Model)   │
                          └────────┬────────┘
                                   │
                                   ▼
┌─────────────────┐     ┌─────────────────┐
│    GraphQL      │◀────│   OrderHub API  │
│   /graphql      │     │   (Queries)     │
└─────────────────┘     └─────────────────┘
```

## 🛠️ Tecnologias

| Categoria | Tecnologia | Versão |
|-----------|------------|--------|
| **Runtime** | .NET | 10.0 |
| **Orquestração** | .NET Aspire | 9.3.1 |
| **Event Store** | Marten + PostgreSQL | 8.17.0 |
| **Read Model** | MongoDB | - |
| **Messaging** | Apache Kafka | - |
| **API** | HotChocolate GraphQL | 15.0.0 |
| **Observability** | OpenTelemetry | 1.13.x |
| **Logging** | Serilog | 4.3.0 |

## 📁 Estrutura do Projeto

```
_pocs/
├── dev/
│   ├── KafkaSimulator/          # Simulador de mensagens Kafka
│   └── OrderHubPoc.Aspire/      # Orquestrador Aspire
├── src/
│   ├── OrderHub.Domain/         # Entidades e contratos
│   ├── OrderHubPoc.Api/         # API GraphQL
│   ├── OrderHubPoc.Application/ # Handlers e Projections
│   ├── OrderHubPoc.CrossCutting/# OpenTelemetry, Logging
│   ├── OrderHubPoc.EventConsumer/ # Worker Kafka
│   ├── OrderHubPoc.Infrastructure/# Kafka Producer
│   └── OrderHubPoc.Ioc/         # Injeção de dependência
└── docs/                        # Documentação detalhada
```

## 🎯 Padrões Arquiteturais

- **Event Sourcing**: Todos os eventos são persistidos no PostgreSQL via Marten
- **CQRS**: Separação entre escrita (Event Store) e leitura (MongoDB)
- **Projections**: Eventos agregados em modelos de leitura otimizados
- **Async Daemon**: Processamento assíncrono de projections
- **Mediator Pattern**: Desacoplamento de handlers

## ⚡ Quick Start

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [.NET Aspire Workload](https://learn.microsoft.com/dotnet/aspire)

```bash
# Instalar workload do Aspire
dotnet workload install aspire
```

### Executando com Aspire (Recomendado)

```bash
# Clonar e navegar para o projeto
cd dev/OrderHubPoc.Aspire

# Executar (inicia todos os serviços)
dotnet run
```

O Aspire irá iniciar automaticamente:
- ✅ **Kafka** (2 brokers): portas 9094, 9095
- ✅ **PostgreSQL**: porta 5432
- ✅ **MongoDB**: porta 27018
- ✅ **EventConsumer**: Worker de processamento
- ✅ **API**: http://localhost:5000
- ✅ **Kafka Simulator**: Gerador de mensagens

### Acessando

| Serviço | URL |
|---------|-----|
| **Aspire Dashboard** | http://localhost:15000 |
| **GraphQL Playground** | http://localhost:5000/graphql |
| **Swagger (REST)** | http://localhost:5000/swagger |
| **Métricas (API)** | http://localhost:9097/metrics |
| **Métricas (Consumer)** | http://localhost:9096/metrics |

## 📊 Exemplos GraphQL

### Listar pedidos com paginação

```graphql
query {
  orders(skip: 0, take: 10) {
    items {
      orderId
      customerName
      totalAmount
    }
    pageInfo { hasNextPage }
    totalCount
  }
}
```

### Snapshot de pedido (Event Sourcing)

```graphql
query {
  orderSnapshotByVersion(orderId: 12345, version: 2) {
    order { orderId totalAmount }
    version
    totalVersions
    snapshotTimestamp
  }
}
```

### Histórico completo de versões

```graphql
query {
  orderSnapshotHistory(orderId: 12345) {
    version
    eventType
    snapshotTimestamp
    order { totalAmount }
  }
}
```

## 📚 Documentação

| Documento | Descrição |
|-----------|-----------|
| [QUICK_START_ASPIRE](docs/QUICK_START_ASPIRE.md) | Guia rápido com Aspire |
| [GRAPHQL_ENDPOINT](docs/GRAPHQL_ENDPOINT.md) | Documentação completa do GraphQL |
| [EVENT_AGGREGATION](docs/EVENT_AGGREGATION.md) | Como funciona a agregação de eventos |
| [MONGODB_PROJECTION](docs/MONGODB_PROJECTION.md) | Detalhes das projections MongoDB |
| [USAGE_EXAMPLES](docs/USAGE_EXAMPLES.md) | Exemplos de uso detalhados |
| [IMPLEMENTATION_SUMMARY](docs/IMPLEMENTATION_SUMMARY.md) | Resumo da implementação |

## 🔍 Observabilidade

O projeto inclui observabilidade completa via OpenTelemetry:

- **Traces distribuídos**: Kafka → Consumer → PostgreSQL → MongoDB
- **Métricas**: Prometheus endpoints em `/metrics`
- **Logs estruturados**: Serilog com correlação de traces
- **Dashboard**: Visualização no Aspire Dashboard

### Traces incluem:

- Operações GraphQL (nome da query, duração)
- Queries PostgreSQL (Marten/Event Store)
- Operações MongoDB (Read Model)
- Mensagens Kafka (Consumer)

## 🧪 Testando

### Enviar evento de pedido manualmente

```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": 12345,
    "customerId": 1001,
    "customerName": "João Silva",
    "totalAmount": 150.50,
    "orderDate": "2026-04-20T10:00:00Z",
    "shippingAddress": {
      "street": "Rua das Flores, 123",
      "city": "São Paulo",
      "state": "SP",
      "zipCode": "01234-567",
      "country": "Brasil"
    }
  }'
```

### Consultar via GraphQL

```bash
curl -X POST http://localhost:5000/graphql \
  -H "Content-Type: application/json" \
  -d '{"query": "{ orders { items { orderId customerName } } }"}'
```

## 📝 Notas

- O Kafka Simulator gera mensagens automaticamente quando habilitado
- As projections são processadas de forma assíncrona pelo Event Consumer
- A API usa `ConfigurePostgresReadOnly()` para evitar polling desnecessário
- Snapshots são reconstruídos on-demand a partir do Event Store

## 🔗 Links Úteis

- [Sugestão de Design para listagem de eventos](https://v0.app/chat/resumo-historico-pedido-rCf4MD9m864)
- [HotChocolate Documentation](https://chillicream.com/docs/hotchocolate)
- [Marten Documentation](https://martendb.io/)
- [.NET Aspire](https://learn.microsoft.com/dotnet/aspire)

---

**Desenvolvido como PoC para Plataforma de Pedidos** 🚀
