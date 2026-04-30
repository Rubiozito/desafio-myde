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
| Autenticação | JWT Bearer (Microsoft.AspNetCore.Authentication.JwtBearer) |
| Hash de senha | BCrypt.Net-Next |
| Fila assíncrona | AWS SQS via AWSSDK + LocalStack |
| Documentação | OpenAPI (built-in .NET 9+) |

---

## Estrutura de Pastas

```
desafioMyde/
├── Domain/
│   ├── Entities/          # Modelos do banco (Tenant, User, Client, Proposal)
│   └── Enums/             # ProposalStatus, UserRole, ProposalType
│
├── Modules/               # Organização por feature (espelho do padrão Python)
│   ├── Auth/
│   │   ├── Controllers/   # AuthController  → POST /api/auth/login
│   │   ├── Services/      # AuthService (JWT + BCrypt)
│   │   └── DTOs/
│   ├── Clients/
│   │   ├── Controllers/   # ClientsController
│   │   ├── Services/      # ClientService
│   │   ├── Repositories/  # ClientRepository (EF Core)
│   │   └── DTOs/
│   ├── Proposals/
│   │   ├── Controllers/   # ProposalsController
│   │   ├── Services/      # ProposalService
│   │   ├── Repositories/  # ProposalRepository
│   │   └── DTOs/
│   └── Webhooks/
│       ├── Controllers/   # WebhooksController → POST /api/webhooks/bank-callback
│       ├── Services/      # WebhookService (processa callbacks)
│       └── DTOs/
│
├── Infrastructure/
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   ├── Configurations/ # Fluent API (EF Core)
│   │   ├── Migrations/     # geradas via dotnet ef
│   │   └── DatabaseSeeder.cs
│   ├── Messaging/
│   │   ├── ISqsService.cs
│   │   ├── SqsService.cs   # Publica mensagens no SQS
│   │   └── ProposalWorker.cs # BackgroundService — consome fila e chama Mock Bank
│   └── ExternalServices/
│       ├── IMockBankClient.cs
│       └── MockBankClient.cs # HttpClient para Mock Bank (porta 8001)
│
└── Common/
    ├── Pagination/        # PagedResult<T>
    └── Extensions/        # ServiceCollectionExtensions, ClaimsPrincipalExtensions
```

---

## Como Rodar

### Pré-requisitos
- .NET 10 SDK
- Docker + Docker Compose

### 1. Suba a infraestrutura
```bash
docker-compose up -d
```
Isso inicia: **PostgreSQL 5432**, **LocalStack 4566** e **Mock Bank 8001**.

### 2. Instale o EF Core CLI (se não tiver)
```bash
dotnet tool install --global dotnet-ef
```

### 3. Crie o banco e rode as migrations
```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 4. Inicie a API
```bash
dotnet run
```
A API estará disponível em `http://localhost:8000`.

### 5. Acesse a documentação OpenAPI
```
http://localhost:8000/openapi/v1.json
```

---

## Variáveis de Configuração (`appsettings.json`)

| Chave | Valor padrão | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Host=localhost;Port=5432;...` | PostgreSQL |
| `Jwt:Secret` | `change-me-...` | Segredo JWT (mín. 32 chars) |
| `Sqs:ServiceUrl` | `http://localhost:4566` | LocalStack SQS |
| `Sqs:QueueUrl` | `http://localhost:4566/000000000000/proposals-queue` | URL da fila |
| `MockBank:BaseUrl` | `http://localhost:8001` | Mock Bank |

---

## Endpoints

### Auth
| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/auth/login` | Login — retorna JWT |

### Clientes (requer JWT)
| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/clients` | Cadastrar cliente |
| GET | `/api/clients?page=1&pageSize=20` | Listar (paginado) |
| GET | `/api/clients/{id}` | Buscar por ID |
| PUT | `/api/clients/{id}` | Atualizar |

### Propostas (requer JWT)
| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/proposals/simulate` | Solicitar simulação (async, 202) |
| POST | `/api/proposals/{id}/submit` | Incluir proposta no banco (async, 202) |
| GET | `/api/proposals` | Listar com filtros |
| GET | `/api/proposals/{id}` | Buscar por ID |

### Webhooks (público)
| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/webhooks/bank-callback` | Receber callback do Mock Bank |

---

## Usuários Seed

| Tenant | Email | Senha | Role |
|---|---|---|---|
| Empresa Alpha | `admin@alpha.com` | `Password@123` | Admin |
| Empresa Beta | `admin@beta.com` | `Password@123` | Admin |

---

## Fluxo Assíncrono

```
1. POST /api/proposals/simulate
   → Cria proposal (status: pending)
   → Publica mensagem no SQS

2. ProposalWorker (BackgroundService)
   → Consome a mensagem
   → Atualiza status para "processing"
   → Chama POST /api/simular no Mock Bank
   → Mock Bank retorna 202 + protocol

3. Mock Bank (2-5s depois)
   → Chama POST /api/webhooks/bank-callback
   → WebhookService atualiza status + dados da proposta
```

