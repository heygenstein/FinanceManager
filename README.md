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
- **Markets page**
  - Watchlist of BIST stocks, crypto, currencies and funds, with search (for example "aselsan" finds ASELS.IS)
  - Live price, intraday sparkline and 52-week range for each instrument
  - Price chart from stored daily closes (1 month to 5 years)
  - TCMB indicative exchange rates with daily change
  - Data source status: last successful fetch per source, a stale-data warning in the masthead and a "refresh now" button
- **KAP and news** ("Gündem")
  - KAP disclosures, classified as important, normal or noise by subject (circuit-breaker notices and form updates are hidden by default)
  - Filters: important, my watchlist, all; last 1, 3 or 7 days. Watchlist companies are marked
  - Economy headline wire from AA, Bloomberg HT, TRT Haber and Dünya: headline, source, time and link only. Headlines that mention a watchlist company are tagged
  - The front page shows today's important disclosures and the latest headlines
- **IPO desk** ("Halka arz masası")
  - Applications under SPK review with application date and waiting time; new entries and companies leaving the list are tracked
  - Approvals: each new SPK weekly bulletin is downloaded once, only its approvals section is read, and listed company names are matched in it (the sanctions section with personal data is never read or stored)
  - IPO steps on KAP: share sale information form, prospectus, price determination report, book building (bond and warrant notices are filtered out)
  - The front page shows a one-line IPO summary
- **Alerts** ("Alarm masası")
  - Rules: price above or below a level, daily move above a percentage, watchlist company KAP disclosure, new IPO application, IPO approval
  - Each event is reported once (unique key); price alerts fire at most once a day; events from before a rule was created are not reported
  - Notification inbox with unread count in the masthead and a toast when a new one arrives while the app is open
  - Morning summary at 08:30 (or when the PC is turned on later): markets, watchlist movers, KAP, IPOs and the ledger
  - Optional Telegram delivery: the bot token lives in user secrets; request logging is disabled for that client so the token never reaches log files
- **Morning newspaper** (/gazete)
  - An 8-page paper for a mostly developer audience, built from free RSS feeds: front page, technology (2), economy (2), sports (2), deals (last page)
  - Technology (The Verge, Ars Technica, TechCrunch, Wired, MIT Technology Review, BBC, Engadget, Hacker News) and world economy (BBC, CNBC, Financial Times) come from international sources and are machine-translated to Turkish **on this PC** (see "Local translator"); the original headline is shown on hover. Sports is Turkish
  - Deals: tech products only, prices in TL, from Teknoblog's deals feed, a deal community feed (filtered to gadgets) and the discount headlines of Turkish tech sites
  - How-to guides, "best X" lists and coupon posts are filtered out
  - Read without leaving the paper: clicking a headline opens a reading panel with the full story, fetched from the outlet on demand, reduced to plain paragraphs (SmartReader) and translated when foreign. The text is kept in memory for a few hours and never stored in the database. Paywalled pages (FT) and sites that refuse automated requests show the summary and a link instead. Ctrl+click opens the outlet's site
  - Sharper photos: small feed thumbnails are swapped for the large version (BBC, Hürriyet), and stories whose feed has no photo get the article's own cover image (og:image)
  - The same story from several outlets is merged; the more outlets carry it, the higher it ranks, so the lead story is chosen by coverage, not by hand
  - Headline, the outlet's short summary and photo (loaded from the outlet), with a link to the full story; SEO and TV-guide junk is filtered out
  - Paper sheets that turn from the spine with a 3D page-flip (arrow keys, page corner, side buttons or swipe); economy pages carry markets, TCMB rates, KAP and IPO boxes
- **Email newsletter** ("Arkadaş baskısı")
  - A shared morning edition sent by email at 08:30 to friends who asked for it, in newspaper order: technology with photos, economy (markets, TCMB rates, important KAP disclosures, IPO status, world stories), sports, deals, with a "not investment advice" note
  - No personal data: the ledger and the watchlist are never included
  - One separate email per recipient, so nobody sees the other addresses; addresses stay in the local database and are never logged
  - Sent once per day; if the PC starts after 08:30, it is sent until 12:00
  - Newspaper-style HTML email plus a plain-text part; browser preview and a "send me a test" button
  - Gmail SMTP (MailKit) with an app password stored in user secrets
- **Background jobs** (Hangfire): price history every 30 minutes during the session and twice a day; TCMB rates after 15:40 on weekdays; KAP every 5 minutes (07:00-24:00); news feeds every 15 minutes; SPK IPO list and bulletins four times a day on weekdays; alerts every 5 minutes; morning summary at 08:30. On startup, data missed while the PC was off is fetched.
- **Transactions**: grouped by day, filters (type, category, month, search), delete with undo
- **Command palette** (`Ctrl K`) and shortcuts (`N` new expense, `G` new income)
- **Sample data**: generates six months of realistic transactions and removes them without touching real ones

## Tech stack

| Area     | Technology |
| -------- | ---------- |
| Backend  | .NET 10, ASP.NET Core Minimal APIs, EF Core 10, PostgreSQL 18 (Npgsql), Hangfire (PostgreSQL storage), Serilog |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS 4, shadcn/ui (Radix, restyled), TanStack Query, Recharts, Motion, NumberFlow, cmdk, Sonner; fonts: Fraunces, IBM Plex |
| Tests    | xUnit: business rules with in-memory fakes, parsers with sample TCMB XML and Yahoo JSON |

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
| `FinanceManager.Infrastructure.Tests` | Parser tests (TCMB XML, Yahoo JSON)                   | Infrastructure              |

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

### Email newsletter (Gmail)

Turn on 2-step verification, create an app password at myaccount.google.com/apppasswords, then:

```powershell
dotnet user-secrets set "Email:Username" "<gmail address>" --project src/FinanceManager.Api
dotnet user-secrets set "Email:Password" "<app password>" --project src/FinanceManager.Api
```

Add subscribers on the "Bülten" page, preview the edition, and send yourself a test first.

### Local translator (optional, for the newspaper)

Foreign news is translated by a small offline model, [Helsinki-NLP/opus-mt-tc-big-en-tr](https://huggingface.co/Helsinki-NLP/opus-mt-tc-big-en-tr) (CC-BY 4.0), run with CTranslate2. No text leaves the PC; the server listens on 127.0.0.1:5057 only. Needs Python 3.10+.

```powershell
.\tools\translator\setup.ps1   # once: Python env + model (~1 GB download, ~230 MB on disk)
```

`start.ps1` starts the translator together with the API and stops it on exit. Without it the app still works: foreign news waits untranslated and is retried every 15 minutes. Machine translation is readable but not perfect.

### Telegram (optional)

Create a bot with @BotFather, send it a message, get your chat id from @userinfobot, then:

```powershell
dotnet user-secrets set "Telegram:BotToken" "<token>" --project src/FinanceManager.Api
dotnet user-secrets set "Telegram:ChatId" "<chat id>" --project src/FinanceManager.Api
```

Without these settings notifications stay in the in-app inbox.

### Run (daily use)

```powershell
.\start.ps1
```

The script builds the client into `src/FinanceManager.Api/wwwroot`, starts the API and opens http://localhost:5104. Pending migrations are applied automatically. Logs are written to `src/FinanceManager.Api/logs/`. The Hangfire dashboard is at http://localhost:5104/hangfire and is reachable from this computer only.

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
| Market overview, watchlist quotes | Yahoo Finance chart endpoint | Unofficial and free, personal use only. BIST and futures are about 15 minutes delayed. Cached for 60 seconds per symbol. |
| Daily price history | Yahoo Finance chart endpoint | Stored in PostgreSQL; fetched incrementally (only the missing days). |
| Instrument search | Yahoo Finance search endpoint | Unofficial; cached for 10 minutes. |
| KAP disclosures | KAP website search endpoint (`kap.org.tr/tr/api/disclosure/members/byCriteria`) | Unofficial, personal low-frequency use. Commercial use needs MKK's licensed KAP data service. |
| Economy headlines | RSS: AA, Bloomberg HT, TRT Haber, Hürriyet, Dünya | Headline, link and time (kept for 14 days). |
| Newspaper | RSS: international tech and business feeds, Turkish sports feeds, Teknoblog deals, a deal community feed, Turkish tech sites | Headline, short summary, photo link and time (kept for 14 days). Photos load from the outlet; every story links to the original. |
| Translation | Helsinki-NLP opus-mt-tc-big-en-tr, run locally | CC-BY 4.0. Offline; no text is sent anywhere. |
| Full story text | The outlet's article page, on demand | Only for stories from the feeds above, when you open one; extracted with SmartReader (Apache-2.0), kept in memory only. |
| IPO applications | SPK "İlk halka arz başvurusu" page | Official, HTML table. |
| IPO approvals | SPK weekly bulletins (PDF, read with PdfPig) | Official. Approval is detected by company name in the approvals section; a missed spelling shows up as "left the list". |
| Exchange rates | TCMB (`tcmb.gov.tr/kurlar/yyyyMM/ddMMyyyy.xml`) | Official and free. Published around 15:30 on business days. |
| Gram gold | Calculated | Gold (USD/oz) × USD/TRY ÷ 31.1035 |

## Roadmap

- [x] Phase 0: layered architecture, DI, PostgreSQL, unit tests
- [x] React UI: morning dashboard, transactions, command palette, market overview
- [x] Phase 1: Market data stored in the database, background jobs (Hangfire), watchlist, TCMB rates
- [x] Phase 2: KAP disclosures and news
- [x] Phase 3: IPO tracking
- [x] Phase 4: Alert rules and Telegram notifications
- [ ] Phase 5: Signals (volume anomalies, 52-week highs, RSI) and detailed charts
- [ ] Phase 6: Budget, portfolio, net worth
- [ ] Phase 7: Bank loan and deposit offers
