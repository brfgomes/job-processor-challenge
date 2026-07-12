# JobProcessor

Um serviço de processamento de tarefas em background construído com .NET 10, MongoDB e RabbitMQ.

> Desafio técnico: expor uma API que recebe tarefas para processamento em background, processá-las com um ou mais workers, suportar retentativas com limite máximo de tentativas, lidar com concorrência entre workers de forma segura e rastrear o status da tarefa de ponta a ponta.

## Como funciona

```
Client -> POST /jobs -> API
                         |-- persiste Job (Pending) no MongoDB
                         |-- publica JobCreated no RabbitMQ (MassTransit)

Worker(s) <- consome JobCreated
   |-- reivindica a tarefa de forma atômica (Pending -> Processing)
   |-- resolve o handler para o tipo da tarefa (Strategy + Factory)
   |-- em caso de sucesso: Processing -> Completed
   |-- em caso de falha: attempts++ -> Pending (retry) ou Failed (limite de tentativas atingido)

Client -> GET /jobs/{id} -> status atual, tentativas, último erro
```

## Stack

- .NET 10 / ASP.NET Core (minimal APIs)
- MongoDB (persistência e estado da tarefa)
- RabbitMQ + MassTransit v8 (mensageria)
- Serilog (logging estruturado), health checks
- xUnit, Testcontainers (testes)
- Docker + Docker Compose

## Executando

```bash
docker compose up --build
```

- API: http://localhost:8080 (Swagger em `/swagger`)
- RabbitMQ management: http://localhost:15672 (guest/guest)

Criando uma tarefa:

```bash
curl -X POST http://localhost:8080/jobs \
  -H "Content-Type: application/json" \
  -d '{"type": "SendEmail", "payload": {"to": "user@example.com", "subject": "Hello"}}'
```

Consultando o status:

```bash
curl http://localhost:8080/jobs/{id}
```

Rodando os testes (os testes de integração exigem Docker para o Testcontainers):

```bash
dotnet test
```

## Arquitetura

Clean Architecture com uma regra de dependência estrita:

```
src/
  JobProcessor.Domain          # Entidade Job, máquina de estados, regras de domínio. Sem dependências.
  JobProcessor.Application     # Use cases, interfaces (IJobRepository, IJobQueue, IJobHandler), DTOs.
  JobProcessor.Infrastructure  # Repositório MongoDB, configuração do MassTransit, consumer, handlers.
  JobProcessor.Api             # Endpoints HTTP, validação, composition root.
  JobProcessor.Worker          # Host do consumer, composition root.
tests/
  JobProcessor.UnitTests
  JobProcessor.IntegrationTests
```

MongoDB.Driver e MassTransit nunca vazam para Domain ou Application; essas camadas conhecem apenas as interfaces.

## Decisões de arquitetura e trade-offs

- **Retry é uma regra de domínio.** `Job.MarkAsFailed()` decide entre retentar (volta para `Pending`) ou falha terminal (`Failed`) com base em `Attempts`/`MaxAttempts`. O consumer apenas orquestra.
- **As transições de status são uma máquina de estados explícita dentro da entidade**, implementada como uma transition table com setters privados. O padrão State formal do GoF foi considerado e descartado: os estados não têm comportamento divergente, apenas restrições de transição, então uma classe por estado adicionaria indireção sem benefício. Se os estados passassem a ter comportamentos distintos, a refatoração para State seria natural.
- **Strategy + Factory para os handlers de tarefa.** Cada tipo de tarefa tem seu próprio `IJobHandler`; uma factory o resolve via DI. Novos tipos de tarefa são adicionados sem tocar no worker (OCP).
- **Concorrência por reivindicação atômica.** Workers reivindicam tarefas com um `FindOneAndUpdate` atômico (`Pending -> Processing`), garantindo que múltiplos workers nunca processem a mesma tarefa. Os consumers são idempotentes para status terminais.
- **Deliberadamente não utilizados:** MediatR, AutoMapper, repositórios genéricos, CQRS, outbox pattern. Avaliados e descartados por serem desproporcionais ao escopo; cada um adicionaria indireção sem resolver um problema real deste serviço.

## Modelo de status

`Pending -> Processing -> Completed`
`Processing -> Pending` (retry, enquanto attempts < max)
`Processing -> Failed` (limite de tentativas atingido, ou tipo de tarefa desconhecido)

`Completed` e `Failed` são terminais.