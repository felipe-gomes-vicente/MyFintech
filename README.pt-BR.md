# MyFintech — Sistema Bancário MVP (Pix Simulado + Análise de Risco com IA)

[English](README.md) | **Português (Brasil)**

Aplicação financeira *end-to-end* focada em integridade transacional (**ACID**) para transferências Pix simuladas, com **Análise de Risco consultiva** baseada em IA (**Google Gemini**), resposta estruturada em JSON, auditoria em banco de dados e *fallback* gracioso.

---

## Demonstração

![Demo MyFintech](myfintech-demo.gif)

**[Assistir ao vídeo completo em HD (`myfintech-demo.mp4` — 1280x720, 30fps)](myfintech-demo.mp4)**

> Gravado ao vivo com a API `.NET 10`, SQL Server, frontend React e Google Gemini em execução:
> saldo e extrato em tempo real, análise de risco baixo (`Score 10/100`), transferência Pix atômica (ACID), crédito instantâneo no destinatário, alerta de risco elevado (`Score 85/100`) e bloqueio de saldo insuficiente (`HTTP 400`).

---

## Sumário

- [Funcionalidades](#funcionalidades)
- [Arquitetura e Estrutura](#arquitetura-e-estrutura)
- [Stack Tecnológica](#stack-tecnológica)
- [Pré-requisitos](#pré-requisitos)
- [Configuração de Ambiente](#configuração-de-ambiente)
- [Como Executar Localmente](#como-executar-localmente)
- [Banco de Dados e Seed Inicial](#banco-de-dados-e-seed-inicial)
- [Endpoints da API](#endpoints-da-api)
- [Análise de Risco com IA (Segurança e Resiliência)](#análise-de-risco-com-ia-segurança-e-resiliência)
- [Testes e Validação](#testes-e-validação)
- [Fluxo de Git](#fluxo-de-git)

---

## Funcionalidades

- **Consulta de Saldo:** exibe o saldo atual da conta selecionada.
- **Extrato Recente:** lista as últimas 10 transações (entradas e saídas) da conta.
- **Transferência Pix (ACID):** realiza débito na origem, crédito no destino e registro da transação dentro de uma única `IDbContextTransaction`, com *rollback* automático em caso de falha.
  - Valida valor maior que zero, contas diferentes, existência das contas e saldo suficiente (`HTTP 400`).
- **Análise de Risco com IA (Consultiva):** avalia o histórico real da conta antes do envio do Pix e retorna `riskLevel` (`low`, `medium`, `high` ou `unavailable`), `riskScore` (`0–100`), motivo e ação sugerida.
  - A IA **nunca** executa débitos nem bloqueia o Pix se estiver indisponível.
  - Toda análise é registrada em tabela de auditoria (`PixRiskAnalyses`).

---

## Arquitetura e Estrutura

O repositório mantém apenas dois diretórios principais na raiz:

```text
MyFintech/
├── MyFintech.Api/                          # Backend ASP.NET Core Web API (.NET 10)
│   ├── Controllers/
│   │   ├── AccountsController.cs           # Saldo e extrato
│   │   ├── TransactionsController.cs       # Transferências Pix
│   │   └── AiController.cs                 # Análise de risco Pix
│   ├── Application/
│   │   ├── DTOs/                           # TransferRequest, PixRiskDtos
│   │   ├── Interfaces/                     # ITransactionService, IPixRiskAiService
│   │   └── Services/                       # TransactionService
│   ├── Domain/
│   │   ├── Entities/                       # Account, Transaction, PixRiskAnalysis
│   │   └── Interfaces/                     # IAccountRepository, IUnitOfWork
│   ├── Infrastructure/
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── DbInitializer.cs            # Migrate() + Seed automático
│   │   │   └── Configurations/             # Fluent API (IEntityTypeConfiguration)
│   │   ├── Migrations/                     # InitialCreate, AddPixRiskAnalyses
│   │   ├── Repositories/                   # AccountRepository, UnitOfWork
│   │   └── Services/                       # GeminiPixRiskService
│   ├── Properties/launchSettings.json      # Perfil http: http://localhost:5284
│   ├── MyFintech.Api.http                  # Requisições prontas para teste
│   ├── .env.example
│   └── Program.cs
├── my-fintech-web/                         # Frontend React + Vite + Tailwind v4
│   ├── src/
│   │   ├── components/Dashboard.jsx        # Saldo, Pix, Análise de Risco e Extrato
│   │   ├── services/api.js                 # Cliente HTTP da API
│   │   └── App.jsx
│   ├── .env.example
│   └── package.json
├── docker-compose.yml                      # SQL Server 2022 via variáveis do .env
├── MyFintech.slnx
├── README.md
└── README.pt-BR.md
```

---

## Stack Tecnológica

| Camada | Tecnologias |
| --- | --- |
| **Backend** | C#, ASP.NET Core Web API (`.NET 10`), Entity Framework Core `10.0.8`, `DotNetEnv` |
| **Banco de Dados** | SQL Server 2022 (container Docker no Linux) |
| **Frontend** | React `19.3.1`, Vite `8.4.5`, Tailwind CSS `4.3.5` |
| **IA** | Google Gemini API (`gemini-2.5-flash` via `HttpClient` tipado) |
| **Segurança** | `Microsoft.OpenApi 2.13.1`, `System.Security.Cryptography.Pkcs 10.0.16` |

---

## Pré-requisitos

- **.NET SDK 10.x**
- **Node.js** (v20+ recomendado) e **npm**
- **Docker** e **Docker Compose** (ou uma instância SQL Server acessível)
- *(Opcional)* Chave da API do **Google Gemini** para análise de risco real — sem a chave, o *fallback* gracioso entra em ação automaticamente.

---

## Configuração de Ambiente

Os arquivos `.env` são ignorados pelo `.gitignore`. Nunca commite credenciais ou chaves de API.

### Backend (`MyFintech.Api/.env`)

Baseado em `MyFintech.Api/.env.example`:

```env
DB_HOST=localhost
DB_PORT=1433
DB_NAME=MyFintechDb
DB_USER=sa
DB_PASSWORD=SuaSenhaForteAqui!

# Opcional — análise de risco com Google Gemini
GEMINI_API_KEY=sua_chave_aqui
GEMINI_MODEL=gemini-2.5-flash
GEMINI_TIMEOUT_SECONDS=8
```

### Frontend (`my-fintech-web/.env`)

Baseado em `my-fintech-web/.env.example`:

```env
VITE_API_URL="http://localhost:5284/api"
```

---

## Como Executar Localmente

### 1. Subir o SQL Server (Docker)

```bash
docker compose --env-file MyFintech.Api/.env up -d
```

> Caso já exista um container SQL Server utilizando a porta `1433`, pule esta etapa ou ajuste `DB_PORT` em `MyFintech.Api/.env`.

### 2. Iniciar a API (`MyFintech.Api`)

```bash
cd MyFintech.Api
dotnet run --launch-profile http
```

- URL base: `http://localhost:5284`
- Ao subir, `DbInitializer.Initialize()` executa automaticamente `context.Database.Migrate()` e popula as contas iniciais (se a tabela `Accounts` estiver vazia).

### 3. Iniciar o Frontend (`my-fintech-web`)

Em outro terminal:

```bash
cd my-fintech-web
npm install
npm run dev
```

- Acesse a URL exibida pelo Vite (geralmente `http://localhost:5173`).

---

## Banco de Dados e Seed Inicial

### Tabelas

- **`Accounts`:** `Id` (`uniqueidentifier`), `OwnerName` (`nvarchar(100)`), `Balance` (`decimal(18,2)`), `CreatedAt` (`datetime2`).
- **`Transactions`:** `Id` (`uniqueidentifier`), `SourceAccountId` (FK Restrict), `DestinationAccountId` (FK Restrict), `Amount` (`decimal(18,2)`), `TransactionDate` (`datetime2`, UTC).
- **`PixRiskAnalyses`:** `Id` (`uniqueidentifier`), `SourceAccountId` (indexado), `DestinationAccountId`, `Amount` (`decimal(18,2)`), `RiskLevel` (`nvarchar(20)`), `RiskScore` (`int`), `Reason` (`nvarchar(500)`), `ModelUsed` (`nvarchar(100)`), `UsedFallback` (`bit`), `AnalyzedAt` (`datetime2`).

### Contas de Teste (Seed)

| Titular | ID da Conta | Saldo Inicial |
| --- | --- | --- |
| Conta de Teste do Felipe | `11111111-1111-1111-1111-111111111111` | `R$ 5.000,00` |
| João (Destinatário) | `22222222-2222-2222-2222-222222222222` | `R$ 1.500,00` |

### Migrations manuais (opcional)

```bash
dotnet ef migrations add <NomeDaMigration> --project MyFintech.Api --output-dir Infrastructure/Migrations
dotnet ef database update --project MyFintech.Api
```

---

## Endpoints da API

Você pode testar todos os endpoints diretamente pelo arquivo [MyFintech.Api/MyFintech.Api.http](MyFintech.Api/MyFintech.Api.http).

### `GET /api/Accounts/{id}/balance`
Retorna o saldo atual da conta (`200 OK` ou `404 Not Found`).

### `GET /api/Accounts/{id}/statement`
Retorna as últimas 10 transações da conta ordenadas por data decrescente (`Type`: `"Debit"` ou `"Credit"`).

### `POST /api/Transactions/transfer`
Executa uma transferência Pix atômica.

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 100.00
}
```

### `POST /api/ai/analyze-pix`
Analisa o risco de uma transferência Pix com base no histórico da conta e registra o resultado em `PixRiskAnalyses`.

**Requisição:**
```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 150.00
}
```

**Resposta (`200 OK`):**
```json
{
  "riskLevel": "low",
  "riskScore": 15,
  "reason": "Valor compatível com o histórico da conta e destino conhecido.",
  "suggestedAction": "proceed",
  "usedFallback": false,
  "analyzedAt": "2026-12-21T21:40:00Z"
}
```

Em caso de ausência de `GEMINI_API_KEY`, erro HTTP ou *timeout*, retorna `200 OK` com `riskLevel: "unavailable"` e `usedFallback: true`.

---

## Análise de Risco com IA (Segurança e Resiliência)

- **Chave exclusiva no backend:** `GEMINI_API_KEY` nunca é exposta com prefixo `VITE_`.
- **Minimização de dados (LGPD):** nenhum nome completo, e-mail ou documento é enviado ao modelo — apenas métricas agregadas (saldo, média de saída, maior saída, quantidade de transações em 24h e se o destino é conhecido).
- **Saída estruturada:** usa `responseMimeType: "application/json"` com normalização de `riskLevel` e `Math.Clamp` em `riskScore` (`0–100`).
- **Timeout curto e logs seguros:** `HttpClient` configurado com `GEMINI_TIMEOUT_SECONDS` (padrão `8s`) e logs estruturados via `ILogger` sem expor a chave de API.
- **Isolamento do núcleo ACID:** o fluxo de transferência em `TransactionService` continua funcionando normalmente mesmo se a IA estiver indisponível.

---

## Testes e Validação

### Backend
```bash
dotnet build MyFintech.Api/MyFintech.Api.csproj
dotnet list MyFintech.Api/MyFintech.Api.csproj package --vulnerable --include-transitive
```

### Frontend
```bash
npm --prefix my-fintech-web run lint
npm --prefix my-fintech-web run build
npm --prefix my-fintech-web audit
```

### Cenários sugeridos no frontend
1. Transferência válida de valor baixo (conferir saldo e extrato nas duas contas).
2. Transferência acima do saldo disponível (deve retornar erro `400`).
3. Análise de risco **sem** `GEMINI_API_KEY` (card cinza `unavailable`, `usedFallback: true`).
4. Análise de risco **com** `GEMINI_API_KEY` para valor baixo (`low`) e valor atípico/alto (`medium`/`high`).
5. Verificar registros de auditoria no SQL Server:
   ```sql
   SELECT * FROM PixRiskAnalyses ORDER BY AnalyzedAt DESC;
   ```

---

## Fluxo de Git

- **`main`:** código estável (evitar commits diretos; integrar via Pull Request).
- **`developer`:** branch ativa de desenvolvimento, testes e integração contínua.
