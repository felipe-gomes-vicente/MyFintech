# MyFintech — Banking MVP (Simulated Pix + AI Risk Analysis)

**English** | [Português (Brasil)](README.pt-BR.md)

An end-to-end financial application focused on **ACID** transactional integrity for simulated Pix transfers, featuring **consultative AI Risk Analysis** (**Google Gemini**), structured JSON output, database audit logging, and graceful fallback.

---

## Live Demo

![MyFintech Demo](myfintech-demo.gif)

**[Watch the full HD video (`myfintech-demo.mp4` — 1280x720, 30fps)](myfintech-demo.mp4)**

> Recorded live against the running `.NET 10` API, SQL Server, React frontend, and Google Gemini API:
> real-time balance & statement, low-risk AI check (`Score 10/100`), atomic Pix transfer (ACID), instant recipient update, high-risk AI alert (`Score 85/100`), and insufficient-balance protection (`HTTP 400`).

---

## Table of Contents

- [Features](#features)
- [Architecture & Structure](#architecture--structure)
- [Tech Stack](#tech-stack)
- [Prerequisites](#prerequisites)
- [Environment Configuration](#environment-configuration)
- [Running Locally](#running-locally)
- [Database & Seed Data](#database--seed-data)
- [API Endpoints](#api-endpoints)
- [AI Risk Analysis (Security & Resilience)](#ai-risk-analysis-security--resilience)
- [Testing & Validation](#testing--validation)
- [Git Workflow](#git-workflow)

---

## Features

- **Balance Inquiry:** displays the current balance of the selected account.
- **Recent Statement:** lists the last 10 transactions (debits and credits) for the account.
- **Pix Transfer (ACID):** debits the source account, credits the destination account, and records the transaction inside a single `IDbContextTransaction`, with automatic rollback on failure.
  - Validates positive amount, distinct accounts, existing accounts, and sufficient balance (`HTTP 400`).
- **Consultative AI Risk Analysis:** evaluates the account's real transaction history before submitting a Pix transfer and returns `riskLevel` (`low`, `medium`, `high`, or `unavailable`), `riskScore` (`0–100`), reason, and suggested action.
  - The AI **never** executes debits or blocks Pix transfers if the external service is unavailable.
  - Every analysis is logged to the `PixRiskAnalyses` audit table.

---

## Architecture & Structure

The repository keeps only two main directories at the root:

```text
MyFintech/
├── MyFintech.Api/                          # ASP.NET Core Web API backend (.NET 10)
│   ├── Controllers/
│   │   ├── AccountsController.cs           # Balance and statement
│   │   ├── TransactionsController.cs       # Pix transfers
│   │   └── AiController.cs                 # Pix risk analysis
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
│   │   │   ├── DbInitializer.cs            # Automatic Migrate() + seed
│   │   │   └── Configurations/             # Fluent API (IEntityTypeConfiguration)
│   │   ├── Migrations/                     # InitialCreate, AddPixRiskAnalyses
│   │   ├── Repositories/                   # AccountRepository, UnitOfWork
│   │   └── Services/                       # GeminiPixRiskService
│   ├── Properties/launchSettings.json      # http profile: http://localhost:5284
│   ├── MyFintech.Api.http                  # Ready-to-run HTTP test requests
│   ├── .env.example
│   └── Program.cs
├── my-fintech-web/                         # React + Vite + Tailwind v4 frontend
│   ├── src/
│   │   ├── components/Dashboard.jsx        # Balance, Pix, Risk Analysis, Statement
│   │   ├── services/api.js                 # API HTTP client
│   │   └── App.jsx
│   ├── .env.example
│   └── package.json
├── docker-compose.yml                      # SQL Server 2022 using .env variables
├── MyFintech.slnx
├── README.md
└── README.pt-BR.md
```

---

## Tech Stack

| Layer | Technologies |
| --- | --- |
| **Backend** | C#, ASP.NET Core Web API (`.NET 10`), Entity Framework Core `10.0.8`, `DotNetEnv` |
| **Database** | SQL Server 2022 (Docker container on Linux) |
| **Frontend** | React `19.3.1`, Vite `8.4.5`, Tailwind CSS `4.3.5` |
| **AI** | Google Gemini API (`gemini-2.5-flash` via typed `HttpClient`) |
| **Security** | `Microsoft.OpenApi 2.13.1`, `System.Security.Cryptography.Pkcs 10.0.16` |

---

## Prerequisites

- **.NET SDK 10.x**
- **Node.js** (v20+ recommended) and **npm**
- **Docker** and **Docker Compose** (or an accessible SQL Server instance)
- *(Optional)* A **Google Gemini** API key for live risk analysis — without it, graceful fallback is triggered automatically.

---

## Environment Configuration

`.env` files are ignored by `.gitignore`. Never commit credentials or API keys.

### Backend (`MyFintech.Api/.env`)

Based on `MyFintech.Api/.env.example`:

```env
DB_HOST=localhost
DB_PORT=1433
DB_NAME=MyFintechDb
DB_USER=sa
DB_PASSWORD=YourStrongPasswordHere!

# Optional — Google Gemini risk analysis
GEMINI_API_KEY=your_api_key_here
GEMINI_MODEL=gemini-2.5-flash
GEMINI_TIMEOUT_SECONDS=8
```

### Frontend (`my-fintech-web/.env`)

Based on `my-fintech-web/.env.example`:

```env
VITE_API_URL="http://localhost:5284/api"
```

---

## Running Locally

### 1. Start SQL Server (Docker)

```bash
docker compose --env-file MyFintech.Api/.env up -d
```

> If another SQL Server container is already bound to port `1433`, skip this step or change `DB_PORT` in `MyFintech.Api/.env`.

### 2. Start the API (`MyFintech.Api`)

```bash
cd MyFintech.Api
dotnet run --launch-profile http
```

- Base URL: `http://localhost:5284`
- On startup, `DbInitializer.Initialize()` automatically runs `context.Database.Migrate()` and seeds the initial accounts (if `Accounts` is empty).

### 3. Start the Frontend (`my-fintech-web`)

In another terminal:

```bash
cd my-fintech-web
npm install
npm run dev
```

- Open the URL shown by Vite (usually `http://localhost:5173`).

---

## Database & Seed Data

### Tables

- **`Accounts`:** `Id` (`uniqueidentifier`), `OwnerName` (`nvarchar(100)`), `Balance` (`decimal(18,2)`), `CreatedAt` (`datetime2`).
- **`Transactions`:** `Id` (`uniqueidentifier`), `SourceAccountId` (FK Restrict), `DestinationAccountId` (FK Restrict), `Amount` (`decimal(18,2)`), `TransactionDate` (`datetime2`, UTC).
- **`PixRiskAnalyses`:** `Id` (`uniqueidentifier`), `SourceAccountId` (indexed), `DestinationAccountId`, `Amount` (`decimal(18,2)`), `RiskLevel` (`nvarchar(20)`), `RiskScore` (`int`), `Reason` (`nvarchar(500)`), `ModelUsed` (`nvarchar(100)`), `UsedFallback` (`bit`), `AnalyzedAt` (`datetime2`).

### Seed Accounts

| Owner | Account ID | Initial Balance |
| --- | --- | --- |
| Conta de Teste do Felipe | `11111111-1111-1111-1111-111111111111` | `R$ 5,000.00` |
| João (Destinatário) | `22222222-2222-2222-2222-222222222222` | `R$ 1,500.00` |

### Manual migrations (optional)

```bash
dotnet ef migrations add <MigrationName> --project MyFintech.Api --output-dir Infrastructure/Migrations
dotnet ef database update --project MyFintech.Api
```

---

## API Endpoints

You can test every endpoint directly from [MyFintech.Api/MyFintech.Api.http](MyFintech.Api/MyFintech.Api.http).

### `GET /api/Accounts/{id}/balance`
Returns the current account balance (`200 OK` or `404 Not Found`).

### `GET /api/Accounts/{id}/statement`
Returns the last 10 transactions ordered by date descending (`Type`: `"Debit"` or `"Credit"`).

### `POST /api/Transactions/transfer`
Executes an atomic Pix transfer.

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 100.00
}
```

### `POST /api/ai/analyze-pix`
Analyzes the risk of a Pix transfer based on the account's history and records the audit entry in `PixRiskAnalyses`.

**Request:**
```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 150.00
}
```

**Response (`200 OK`):**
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

When `GEMINI_API_KEY` is missing, or on HTTP error/timeout, it returns `200 OK` with `riskLevel: "unavailable"` and `usedFallback: true`.

---

## AI Risk Analysis (Security & Resilience)

- **Backend-only API key:** `GEMINI_API_KEY` is never exposed via a `VITE_` variable.
- **Data minimization (LGPD/privacy):** no full names, emails, or documents are sent to the model — only aggregated metrics (balance, average outgoing amount, max outgoing amount, transactions in the last 24h, and whether the destination is known).
- **Structured output:** uses `responseMimeType: "application/json"` with `riskLevel` normalization and `Math.Clamp` on `riskScore` (`0–100`).
- **Short timeout & safe logging:** `HttpClient` configured with `GEMINI_TIMEOUT_SECONDS` (default `8s`) and structured `ILogger` logs without exposing the API key.
- **Isolated ACID core:** `TransactionService` keeps working normally even when the AI provider is unavailable.

---

## Testing & Validation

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

### Suggested Frontend Test Scenarios
1. Valid low-value transfer (verify balance and statement on both accounts).
2. Transfer above available balance (expects `400 Bad Request`).
3. Risk analysis **without** `GEMINI_API_KEY` (gray `unavailable` card, `usedFallback: true`).
4. Risk analysis **with** `GEMINI_API_KEY` for a low value (`low`) and an atypical/high value (`medium`/`high`).
5. Inspect audit records in SQL Server:
   ```sql
   SELECT * FROM PixRiskAnalyses ORDER BY AnalyzedAt DESC;
   ```

---

## Git Workflow

- **`main`:** stable code (avoid direct commits; merge via Pull Request).
- **`developer`:** active development, testing, and integration branch.
