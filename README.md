# FinanceManager

A personal finance dashboard for Turkish markets, built on .NET as a learning project. The goal is a single page to open every morning: personal income and expenses today; FX, gold, BIST, crypto, KAP disclosures, IPOs and alerts in later phases. It uses only free data sources.

[![build](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml/badge.svg)](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml)

The user interface is in Turkish.

## Features

- Morning dashboard with this month's income, expense and net totals
- Add, list and delete income and expense transactions
- Categories filtered by transaction type
- Business rule validation (positive amount, no future dates, category must match the transaction type)

## Tech stack

- .NET 10, C#
- Blazor Web App (Interactive Server) with MudBlazor
- Entity Framework Core 10 with PostgreSQL (Npgsql, snake_case naming)
- Serilog (console and daily rolling files)
- xUnit

## Architecture

A modular monolith: one application, layered projects, one folder per module (`PersonalFinance` today).

| Project                          | Responsibility                                          | References                  |
| -------------------------------- | ------------------------------------------------------- | --------------------------- |
| `FinanceManager.Web`             | Blazor UI, composition root (DI, logging, startup)      | Application, Infrastructure |
| `FinanceManager.Application`     | Services, business rules, repository interfaces         | Domain                      |
| `FinanceManager.Infrastructure`  | EF Core `DbContext`, repositories, migrations           | Application, Domain         |
| `FinanceManager.Domain`          | Domain classes                                          | none                        |
| `FinanceManager.Application.Tests` | Unit tests for business rules (no database)           | Application                 |

Application defines interfaces such as `ITransactionRepository`; Infrastructure implements them. Business rules can be tested without a database.

## Getting started

### Prerequisites

- .NET 10 SDK or later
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
dotnet user-secrets set "ConnectionStrings:FinanceDb" "Host=localhost;Port=5432;Database=financemanager;Username=financemanager;Password=<your-password>" --project src/FinanceManager.Web
```

### Run

```powershell
dotnet run --project src/FinanceManager.Web
```

Open http://localhost:5104. Pending migrations are applied automatically at startup. Logs are written to `src/FinanceManager.Web/logs/`.

### Test

```powershell
dotnet test FinanceManager.slnx
```

### New migration

```powershell
dotnet ef migrations add <Name> --project src/FinanceManager.Infrastructure --startup-project src/FinanceManager.Web --output-dir Persistence/Migrations
```

## Roadmap

- [x] Layered solution and business rules
- [x] Categories
- [x] Phase 0: Dependency Injection, PostgreSQL, Blazor, Serilog, unit tests
- [ ] Phase 1: Market data (TCMB, gold, BIST, crypto), watchlist, background jobs
- [ ] Phase 2: KAP disclosures and news
- [ ] Phase 3: IPO tracking
- [ ] Phase 4: Alert rules and Telegram notifications
- [ ] Phase 5: Signals (volume anomalies, 52-week highs, RSI) and charts
- [ ] Phase 6: Budget, portfolio, net worth
- [ ] Phase 7: Bank loan and deposit offers
