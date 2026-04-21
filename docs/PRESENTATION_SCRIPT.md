# Roteiro de Apresentação: OrderHub PoC (Plataforma de Pedidos)

> **Instruções para a IA Geradora de Slides:**
> Este é um roteiro estruturado para gerar uma apresentação executiva e técnica sobre a "Proof of Concept (PoC) da Plataforma de Pedidos - OrderHub". O público-alvo inclui desenvolvedores, arquitetos de software e stakeholders técnicos. Utilize esse roteiro para criar slides balanceando diagramas, resumos de código (quando necessário) e bullet points claros.

---

## 🟢 PARTE 1: INÍCIO (Contexto e Problema)

### Slide 1: Título
- **Título:** OrderHub - Nova Plataforma de Pedidos
- **Subtítulo:** Construindo um sistema escalável com Event Sourcing e CQRS
- **Apresentador:** [Seu Nome/Cargo]

### Slide 2: O Desafio (O Problema)
- **Contexto:** Plataformas e-commerce tradicionais sofrem com concorrência na base de dados, dificuldade em rastrear o histórico exato do pedido (auditoria) e gargalos de leitura/escrita em cenários de Black Friday.
- **Dores Atuais:** Limitada escalabilidade do banco de dados relacional e falta de visibilidade temporal do ciclo de vida do pedido.

### Slide 3: O Objetivo da PoC
- Provar a viabilidade técnica de uma arquitetura moderna e orientada a eventos para o fluxo de pedidos.
- Avaliar a performance e integração de tecnologias chaves do mercado.
- Garantir rastreabilidade total (histórico e snapshots) e leituras super rápidas.

---

## 🟡 PARTE 2: MEIO (Solução, Arquitetura e Tecnologias)

### Slide 4: Principais Padrões Arquiteturais Adotados
- **Event Sourcing:** Ao invés de salvar o "estado atual", salvamos a "história de eventos" (Pedido Criado, Pagamento Aprovado). Garante auditoria implícita.
- **CQRS:** 
  - *Command* (Escrita): Foco em alta concorrência de ingestão.
  - *Query* (Leitura): Bases otimizadas para busca e listagens rápidas.
- **Event-Driven:** Desacoplamento entre serviços através do envio e consumo de mensagens assíncronas.

### Slide 5: A Arquitetura da Solução
*Sugestão de uso de um diagrama visual nesta tela baseada neste fluxo:*
- **Entrada:** APIs recebem requisições e geram Eventos que são enfileirados no **Apache Kafka**.
- **Processamento / Command:** O **EventConsumer** lê o Kafka e persiste o evento (Event Store) no **PostgreSQL usando o Marten**.
- **Read Model / Query:** O Marten projeta assincronamente (Async Daemon) o estado final agregado para um banco NoSQL de leitura rápida: **MongoDB**.
- **Consumo:** A **OrderHub API** disponibiliza os dados (MongoDB) e snapshots (PostgreSQL) através de uma interface unificada via **GraphQL**.

### Slide 6: A Stack Tecnológica
- **Linguagem & Framework:** C# / .NET 10.0
- **Orquestração de Desenvolvimento:** .NET Aspire 9.3.1 (Tudo sobe com um apertar de botão).
- **Mensageria:** Apache Kafka
- **Mecanismos de Dados:**
  - *PostgreSQL + Marten* (Event Store)
  - *MongoDB* (Read Model)
- **APIs:** HotChocolate (GraphQL)
- **Observabilidade:** OpenTelemetry e Serilog (Visibilidade de ponta a ponta).

### Slide 7: Explorando o GraphQL & Event Sourcing
- **Por que GraphQL?** Flexibilidade máxima para os clientes (Frontend/App) pedirem apenas os dados necessários. Facilita paginação e agregações.
- **Viagem no Tempo:** Graças ao Event Store, disponibilizamos endpoints nativos para buscar "Snapshots" e reconstruir o ciclo de vida:
  - *Qual era o status do pedido ontem às 15h?*
  - *O que mudou da versão 1 para a 3?*

### Slide 8: Observabilidade de Ponta a Ponta
- Com arquitetura distribuída, rastrear gargalos é crítico.
- **Integração OpenTelemetry:** Rastreio desde o início no GraphQL $\rightarrow$ até o enfileiramento no Kafka $\rightarrow$ consumo $\rightarrow$ escrita no Banco.
- Dashboard unificado provido pelo .NET Aspire com traces, logs e métricas. Correção customizada garantindo o reconhecimento claro entre MongoDB e PostgreSQL.

---

## 🔴 PARTE 3: FIM (Resultados, Demonstração e Conclusão)

### Slide 9: Demonstração e Métricas Alcançadas
*(Momento reservado para mostrar a aplicação rodando via Aspire)*
- Subida orgânica do ambiente (`dotnet run`).
- Disparo de eventos de pedidos via endpoints locais.
- Consulta instantânea no MongoDB via interface GraphQL.
- Visualização do rastro (Trace) da requisição no Aspire Dashboard.

### Slide 10: Lições Aprendidas e Benefícios
- **Escalabilidade Absoluta:** O lado de leitura (MongoDB) escala independentemente do de escrita (PostgreSQL).
- **Tempo de Refatoração Reduzido:** Caso o modelo de domínio do lado da leitura mude, basta *re-projetar* (replay) os eventos passados.
- **Desenvolvimento Moderno:** O .NET Aspire removeu quase toda a dor de gerenciar containers com Docker Compose na máquina dos devs.

### Slide 11: Próximos Passos
- Escalabilidade horizontal no Kubernetes (AKS/EKS).
- Criação de novos casos de uso e eventos complexos de domínio.
- Autenticação e autorização das APIs no Gateway.
- Implementação de Circuit Breaker e tratamento de Fallback Messages mais granulares.

### Slide 12: Perguntas e Respostas
- Muito obrigado!
- *[Informações de Contato / Links para Repositório / QRCode]*

