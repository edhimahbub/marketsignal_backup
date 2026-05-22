# MarketSignal

MarketSignal is a news trading dashboard foundation focused on monitoring incoming news, API health, ranking transparency, system health, and platform analytics.

This project is organized to support gradual evolution from mock-driven UI development to real backend and third-party API integration.

---

## Stack

### Frontend
- React
- Vite
- Modular component architecture

### Backend
- ASP.NET Core Web API
- MongoDB
- Layered solution structure

---

## Dashboard Modules

### 1. Incoming News Feed
Displays incoming news items with headline, source, published time, asset/category, sentiment, impact, processing status, and rank.

### 2. API Monitoring
Shows provider health, response times, sync states, ingestion states, and provider-level success/failure counts.

### 3. Ranking Logic
Explains how ranking works using weighted factor breakdowns such as recency, credibility, relevance, sentiment, and volatility.

### 4. System Status and Health
Tracks the operational state of ingestion engine, ranking engine, signal engine, database, jobs, alerts, and recent logs.

### 5. Stats and Analytics
Provides high-level metrics including total news today, sentiment distribution, source-wise counts, top impacted assets, ranking distribution, and processing success rate.

---

## Project Structure

```text
MarketSignal/
├── MarketSignal.Api/             # ASP.NET Core API entry point
├── MarketSignal.Application/     # contracts and DTOs
├── MarketSignal.Domain/          # domain entities
├── MarketSignal.Infrastructure/  # DB and service implementation
├── marketsignal-web/             # React frontend
├── docs/                         # architecture and handoff docs
└── scripts/                      # helper run scripts
```

---

## Frontend Structure

```text
marketsignal-web/src/
├── components/   # reusable UI pieces
├── features/     # feature-specific hooks/data
├── layouts/      # page layouts
├── pages/        # screen composition
└── services/     # config, providers, contracts, API access
```

---

## Setup

### Backend
```bash
cd MarketSignal.Api
dotnet restore
dotnet run
```

### Frontend
```bash
cd marketsignal-web
npm install
npm run dev
```

---

## Frontend Environment

Example file: `marketsignal-web/.env.example`

```env
VITE_API_BASE_URL=http://localhost:5000
VITE_DATA_PROVIDER=mock
```

### Provider modes
- `mock` → uses local mock provider
- `api` → uses real backend API provider

---

## Current Architecture Notes

The frontend already separates presentation from data fetching.

### Current flow
```text
DashboardPage
  -> useDashboardData()
    -> dashboardDataService
      -> mock provider or api provider
```

This makes mock and real API integration easy to swap.

---

## Run and Build

### Frontend development
```bash
cd marketsignal-web
npm run dev
```

### Frontend production build
```bash
cd marketsignal-web
npm run build
```

### Backend build
```bash
dotnet build
```

---

## Known Limitations

- backend dashboard payload is not fully implemented yet
- frontend still uses mock provider by default
- chart visuals are placeholders, not chart library integrations
- search/filter controls are present but not yet wired to actual filtering logic
- authentication and user roles are not included

---

## Recommended Next Improvements

1. Implement unified backend dashboard API
2. Switch frontend to API provider mode
3. Add real search, filters, and sorting logic
4. Replace placeholder charts with a real charting library
5. Add live refresh or websocket support
6. Add auth and protected routes
7. Add detailed news/provider drill-down pages

---

## Developer Handoff

See:
- `docs/architecture.md`
- `docs/handoff.md`
