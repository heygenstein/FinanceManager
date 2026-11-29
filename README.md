# FinanceManager

A desktop app for tracking personal income and expenses, built as a learning project for layered architecture on .NET.

[![build](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml/badge.svg)](https://github.com/heygenstein/FinanceManager/actions/workflows/build.yml)

## Features

- Add and list income and expense transactions
- Categories filtered by transaction type
- Business rule validation (for example: no future dates, category must match the transaction type)

The user interface is in Turkish.

## Tech stack

- .NET 10, C#
- Windows Forms
- Entity Framework Core 10 (code-first migrations)
- SQL Server Express

## Architecture

| Project                    | Responsibility                          | References         |
| -------------------------- | --------------------------------------- | ------------------ |
| `FinanceManager.UI`        | Windows Forms screens                   | Business, Entities |
| `FinanceManager.Business`  | Services and business rules             | DAL, Entities      |
| `FinanceManager.DAL`       | `DbContext`, repositories, migrations   | Entities           |
| `FinanceManager.Entities`  | Domain classes                          | none               |

## Getting started

### Prerequisites

- Windows
- .NET 10 SDK or later
- SQL Server Express, installed as the `.\SQLEXPRESS` instance
- EF Core CLI: `dotnet tool install --global dotnet-ef --version "10.0.*"`

### Run

```powershell
git clone https://github.com/heygenstein/FinanceManager.git
cd FinanceManager

# Create or update the database
dotnet ef database update --project src/FinanceManager.DAL

# Start the app
dotnet run --project src/FinanceManager.UI
```

The connection string uses Windows Authentication and is defined in `src/FinanceManager.DAL/FinanceDbContext.cs`.

## Roadmap

- [x] Layered solution and business rules
- [x] SQL Server persistence with EF Core
- [x] Categories
- [ ] Dependency Injection
- [ ] PostgreSQL and Docker
- [ ] Web API
- [ ] Host application and Windows Service
