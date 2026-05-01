# desafioMyde — API de Gerenciamento de Propostas de Crédito

API multi-tenant para gerenciamento de propostas de crédito, desenvolvida com **ASP.NET Core 10**, **Entity Framework Core 9**, **PostgreSQL** e **AWS SQS (LocalStack)**.

> Adaptação do desafio técnico original (Python/FastAPI) para o ecossistema .NET.

---

## Stack Tecnológica

| Componente | Tecnologia |
|---|---|
| Framework | ASP.NET Core 10 |
| ORM | Entity Framework Core 9 + Npgsql |
| Banco de dados | PostgreSQL 16 |
| Autenticação | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| Hash de senha | BCrypt.Net-Next |
| Fila assíncrona | AWS SQS via AWSSDK.SQS + LocalStack |
| Documentação | OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Scalar UI |
| Rate Limiting | `System.Threading.RateLimiting` (built-in .NET 7+) |
| Testes | xUnit + Moq + FluentAssertions + `WebApplicationFactory` |

---

## Diferenciais Implementados

- ✅ **Testes de integração** — `WebApplicationFactory` com banco in-memory
- ✅ **Dockerfile** — multi-stage build, porta 8000, integrado ao `compose.yaml`
- ✅ **Documentação Swagger/OpenAPI customizada** — Scalar UI interativa com esquema JWT
- ✅ **Tratamento de idempotência no webhook** — protocolo desconhecido, entrega duplicada e status terminal são ignorados silenciosamente
- ✅ **Rate limiting** — 3 políticas distintas (login, API autenticada, webhook)
- ✅ **Validação de CPF** — algoritmo oficial dos dois dígitos verificadores

---

## Estrutura de Pastas

```
desafioMyde/
├── Domain/
│   ├── Entities/           # Tenant, User, Client, Proposal
│   └── Enums/              # ProposalStatus, UserRole, ProposalType
│
├── Modules/                # Organização por feature
│   ├── Auth/Controllers|Services|DTOs
│   ├── Clients/Controllers|Services|Repositories|DTOs
│   ├── Propostas/Controllers|Services|Repositories|DTOs
│   └── Webhooks/Controllers|Services|DTOs
│
├── Infrastructure/
│   ├── Data/               # AppDbContext, Migrations, DatabaseSeeder
│   ├── Messaging/          # SqsService + ProposalWorker (BackgroundService)
│   └── ExternalServices/   # MockBankClient (HttpClient)
│
├── Common/
│   ├── Exceptions/         # DomainExceptions (mapeadas para HTTP 4xx)
│   ├── Middleware/         # ExceptionHandlerMiddleware
│   ├── OpenApi/            # OpenApiExtensions (metadata + Bearer security)
│   ├── Pagination/         # PagedResult<T>
│   ├── RateLimiting/       # RateLimitPolicies (constantes)
│   └── Validators/         # CpfValidator
│
└── desafioMyde.Tests/
    ├── Services/           # Testes unitários (xUnit + Moq)
    └── Integration/        # Testes de integração (WebApplicationFactory)
```

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ou Docker Engine + Compose)

---

## Opção A — Rodar tudo via Docker Compose (recomendado para avaliação)

Este modo sobe **toda a stack** de uma vez: PostgreSQL, LocalStack, Mock Bank e a API .NET.

```bash
docker compose up -d
```

A API estará disponível em `http://localhost:8000`.  
Migrations e seed são aplicados **automaticamente** na inicialização.

> **Nota:** Na primeira execução, o build da imagem .NET pode levar 1–2 minutos.

Verifique que tudo está saudável:
```bash
docker compose ps
curl http://localhost:8001/health   # Mock Bank
curl http://localhost:8000/openapi/v1.json  # API
```

---

## Opção B — Rodar a API localmente (modo desenvolvimento)

Útil para iterar rapidamente com hot-reload.

### 1. Suba apenas a infraestrutura
```bash
docker compose up -d postgres localstack mock-bank
```

### 2. Execute a API
```bash
dotnet run
```

A API estará disponível em `http://localhost:8000`.  
Migrations e seed são aplicados **automaticamente** na inicialização — não é necessário rodar `dotnet ef database update` manualmente.

> **Nota:** Para criar novas migrations após mudanças no schema:
> ```bash
> dotnet tool install --global dotnet-ef   # apenas na primeira vez
> dotnet ef migrations add <NomeDaMigration>
> ```

---

## Documentação Interativa (Scalar UI)

Com a API rodando, acesse:

```
http://localhost:8000/scalar/v1
```

O spec JSON bruto está em:
```
http://localhost:8000/openapi/v1.json
```

Para testar endpoints protegidos na UI:
1. Faça login via `POST /api/auth/login` e copie o `accessToken`
2. Clique em **Authorize** 🔒 no topo da página
3. Cole o token e confirme

> A Scalar UI está disponível em todos os ambientes exceto `Production`.

---

## Rodando os Testes

Os testes unitários não precisam de Docker.  
Os testes de integração usam banco **in-memory** — também sem Docker.

```bash
# Todos os testes
dotnet test

# Apenas unitários
dotnet test --filter "FullyQualifiedName~ServiceTests"

# Apenas integração
dotnet test --filter "FullyQualifiedName~IntegrationTests"
```

---

## Usuários Seed

Criados automaticamente na primeira inicialização:

| Tenant | Email | Senha | Role |
|---|---|---|---|
| Empresa Alpha | `admin@alpha.com` | `Password@123` | Admin |
| Empresa Beta | `admin@beta.com` | `Password@123` | Admin |

> Os dados de cada tenant são **completamente isolados** — um tenant nunca vê dados do outro.

---

## Endpoints

### Auth
| Método | Rota | Auth | Descrição |
|---|---|---|---|
| POST | `/api/auth/login` | — | Login — retorna JWT |

### Clientes
| Método | Rota | Auth | Descrição |
|---|---|---|---|
| POST | `/api/clients` | ✅ | Cadastrar cliente (valida CPF) |
| GET | `/api/clients?page=1&pageSize=20` | ✅ | Listar (paginado, tenant-scoped) |
| GET | `/api/clients/{id}` | ✅ | Buscar por ID |
| PUT | `/api/clients/{id}` | ✅ | Atualizar nome, data de nascimento ou telefone |

### Propostas
| Método | Rota | Auth | Descrição |
|---|---|---|---|
| POST | `/api/proposals/simulate` | ✅ | Solicitar simulação — retorna 202 Accepted |
| POST | `/api/proposals/{id}/submit` | ✅ | Incluir proposta aprovada — retorna 202 Accepted |
| GET | `/api/proposals?status=&type=&clientId=&page=1` | ✅ | Listar com filtros e paginação |
| GET | `/api/proposals/{id}` | ✅ | Buscar por ID |

### Webhooks
| Método | Rota | Auth | Descrição |
|---|---|---|---|
| POST | `/api/webhooks/bank-callback` | — | Receber callback do Mock Bank |

---

## Fluxo Assíncrono

```
1. POST /api/proposals/simulate
   → Valida dados + CPF do cliente
   → Cria proposta (status: Pending)
   → Publica mensagem no SQS
   → Retorna 202 Accepted imediatamente

2. ProposalWorker (BackgroundService)
   → Consome mensagem da fila
   → Atualiza status para Processing
   → Chama POST /api/simular no Mock Bank (recebe protocolo)

3. Mock Bank (2–5 s depois)
   → Chama POST /api/webhooks/bank-callback
   → WebhookService atualiza status e dados da proposta
   → Idempotente: chamadas duplicadas são ignoradas silenciosamente
```

O mesmo fluxo se aplica para `submit` (inclusão de proposta).

---

## Rate Limiting

| Política | Endpoint | Algoritmo | Limite |
|---|---|---|---|
| `rl-auth` | `POST /api/auth/login` | Fixed Window | 10 req / 60 s por IP |
| `rl-api` | Todas as rotas autenticadas | Sliding Window | 100 req / 60 s por usuário (JWT sub) |
| `rl-webhook` | `POST /api/webhooks/bank-callback` | Fixed Window | 120 req / 60 s por IP |

Ao exceder o limite, a API retorna **HTTP 429** com:
```json
{ "title": "Too Many Requests", "status": 429, "detail": "..." }
```

---

## Variáveis de Configuração

Definidas em `appsettings.json` (dev local) ou como variáveis de ambiente no `compose.yaml` (Docker):

| Chave | Padrão | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Host=localhost;Port=5432;Database=teste_tecnico;Username=postgres;Password=postgres` | PostgreSQL |
| `Jwt:Secret` | `change-me-to-a-long-random-secret-key-minimum-32-chars` | Segredo JWT (mín. 32 chars) |
| `Sqs:ServiceUrl` | `http://localhost:4566` | LocalStack SQS |
| `Sqs:QueueUrl` | `.../proposal-processing-queue` | URL da fila principal |
| `Sqs:DlqUrl` | `.../proposal-processing-dlq` | Dead Letter Queue (máx. 3 retentativas) |
| `MockBank:BaseUrl` | `http://localhost:8001` | Mock Bank Server |

> Em Docker, substitua `localhost` pelos nomes dos serviços (`postgres`, `localstack`, `mock-bank`). O `compose.yaml` já faz isso automaticamente.

---

## Decisões de Projeto

| Decisão | Justificativa |
|---|---|
| **.NET 10 em vez de Python/FastAPI** | Adaptação fiel da arquitetura (controllers, services, repositories, DTOs) para o ecossistema C# |
| **EF Core Migrations** | Equivalente ao Alembic — migrations versionadas em `Infrastructure/Data/Migrations/` |
| **Seed automático no startup** | `DatabaseSeeder.SeedAsync()` chamada em `Program.cs`; executa apenas se não houver dados |
| **BackgroundService como worker** | Equivalente ao Lambda/worker Python — consome SQS em loop contínuo com retry automático via visibilidade de mensagem |
| **InMemory DB nos testes** | Tests de integração isolados, sem necessidade de PostgreSQL ou Docker no CI |
| **Scalar em vez de Swagger UI** | UI moderna nativa para `Microsoft.AspNetCore.OpenApi` v10, sem dependência do Swashbuckle |
