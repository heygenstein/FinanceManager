# FinanceManager

A personal finance dashboard for Turkish markets, built as a learning project. It is meant to be the single page you open every morning: live market overview, personal income and expenses, and in later phases KAP disclosures, IPOs and alerts. It uses only free data sources.

[![build](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml/badge.svg)](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml)

The user interface is in Turkish.

## Design: "Sabah Bülteni"

The app looks like a personal morning newspaper, not a generic dashboard:

- A masthead with an issue number (day of the year), a section menu and a "market wire" ticker
- A **headline of the day** written from live market data with fixed sentence templates (no AI, nothing invented), plus a lead paragraph with a drop cap
- Editorial typography: Fraunces for headlines, IBM Plex Sans for text, IBM Plex Mono for figures
- No cards or shadows: columns are separated by thin, double and thick rules; lists use dot leaders
- Print-style charts: solid ink for income, hatched bars for expenses, a single 100% strip for categories
- Paper (day) and night editions

## Features

- **Morning dashboard**
  - Scrolling ticker and market cards with intraday sparklines: BIST 100, USD/TRY, EUR/TRY, gram gold (derived), gold, silver, Brent, Bitcoin, Ethereum
  - Data comes from Yahoo Finance; every price shows its source, time and whether it is delayed
  - Month summary: income, expense (compared with the same days of last month), net and savings rate
  - Charts: monthly cash flow, spending by category, month-to-date spending pace
- **Transactions**: grouped by day, filters (type, category, month, search), delete with undo
- **Command palette** (`Ctrl K`) and shortcuts (`N` new expense, `G` new income)
- **Sample data**: generates six months of realistic transactions and removes them without touching real ones

## Tech stack

| Area     | Technology |
| -------- | ---------- |
| Backend  | .NET 10, ASP.NET Core Minimal APIs, EF Core 10, PostgreSQL 18 (Npgsql), Serilog |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS 4, shadcn/ui (Radix, restyled), TanStack Query, Recharts, Motion, NumberFlow, cmdk, Sonner; fonts: Fraunces, IBM Plex |
| Tests    | xUnit (business rules, no database) |

## Architecture

The backend is a modular monolith: one application made of layered projects, with one folder per module (`PersonalFinance`, `Market`).

| Project                            | Responsibility                                            | References                  |
| ---------------------------------- | --------------------------------------------------------- | --------------------------- |
| `FinanceManager.Client`            | React single-page app                                     | calls the API over HTTP     |
| `FinanceManager.Api`               | HTTP endpoints, composition root, serves the built client | Application, Infrastructure |
| `FinanceManager.Application`       | Services, business rules, interfaces                      | Domain                      |
| `FinanceManager.Infrastructure`    | EF Core, repositories, migrations, market data providers  | Application, Domain         |
| `FinanceManager.Domain`            | Domain classes                                            | none                        |
| `FinanceManager.Application.Tests` | Unit tests with in-memory fakes                           | Application                 |

Application defines interfaces such as `ITransactionRepository` and `IMarketDataProvider`; Infrastructure implements them. A data source can therefore be replaced without changing business logic or the UI.

## Getting started

### Prerequisites

- .NET 10 SDK or later
- Node.js 22 or later
- PostgreSQL 18 on `localhost:5432`
- EF Core CLI (only for creating new migrations): `dotnet tool install --global dotnet-ef --version "10.0.*"`

### Database

Create a login and a database (as the `postgres` superuser):

```sql
CREATE ROLE financemanager LOGIN PASSWORD '<choose-a-password>';
CREATE DATABASE financemanager OWNER financemanager ENCODING 'UTF8';
```

`appsettings.json` holds the connection string without a password. Store the full one in user secrets, which stay outside the repository:

```powershell
dotnet user-secrets set "ConnectionStrings:FinanceDb" "Host=localhost;Port=5432;Database=financemanager;Username=financemanager;Password=<your-password>" --project src/FinanceManager.Api
```

### Run (daily use)

```powershell
.\start.ps1
```

The script builds the client into `src/FinanceManager.Api/wwwroot`, starts the API and opens http://localhost:5104. Pending migrations are applied automatically. Logs are written to `src/FinanceManager.Api/logs/`.

### Develop

Use two terminals. The Vite dev server reloads changes instantly and forwards `/api` to the backend.

```powershell
dotnet run --project src/FinanceManager.Api     # http://localhost:5104
cd src/FinanceManager.Client; npm run dev       # http://localhost:5173
```

### Test

```powershell
dotnet test FinanceManager.slnx
cd src/FinanceManager.Client; npm run lint; npm run build
```

### New migration

```powershell
dotnet ef migrations add <Name> --project src/FinanceManager.Infrastructure --startup-project src/FinanceManager.Api --output-dir Persistence/Migrations
```

## Data sources

| Data | Source | Notes |
| ---- | ------ | ----- |
| Market overview | Yahoo Finance chart endpoint | Unofficial and free, personal use only. BIST and futures are about 15 minutes delayed. Cached for 60 seconds. |
| Gram gold | Calculated | Gold (USD/oz) × USD/TRY ÷ 31.1035 |

## Roadmap

- [x] Phase 0: layered architecture, DI, PostgreSQL, unit tests
- [x] React UI: morning dashboard, transactions, command palette, market overview
- [ ] Phase 1: Market data stored in the database, background jobs (Hangfire), watchlist, TCMB rates
- [ ] Phase 2: KAP disclosures and news
- [ ] Phase 3: IPO tracking
- [ ] Phase 4: Alert rules and Telegram notifications
- [ ] Phase 5: Signals (volume anomalies, 52-week highs, RSI) and detailed charts
- [ ] Phase 6: Budget, portfolio, net worth
- [ ] Phase 7: Bank loan and deposit offers
