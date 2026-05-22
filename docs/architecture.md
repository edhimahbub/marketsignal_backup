# MarketSignal Phase 1 Architecture

## Overview
MarketSignal starts as a two-part system:

1. ASP.NET Core Web API backend
2. React dashboard frontend

## Backend Layers
- `MarketSignal.Domain` holds core business entities
- `MarketSignal.Application` holds use case contracts and DTOs
- `MarketSignal.Infrastructure` holds DB and external integration code
- `MarketSignal.Api` exposes HTTP endpoints

## Frontend Layers
- `src/pages` for page-level screens
- `src/components` for reusable UI
- `src/features` for dashboard-specific logic
- `src/services` for API integration
- `src/layouts` for shared structure

## Why this structure
- avoids monolithic code early
- makes future ingestion/ranking modules easier to add
- keeps UI and API maintainable as the system grows
