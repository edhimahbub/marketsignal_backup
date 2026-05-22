# MarketSignal Developer Handoff

## Current State
MarketSignal currently provides a polished frontend dashboard shell with modular sections for:
- incoming news feed
- API monitoring
- ranking explanation
- system status and health
- stats and analytics

The frontend is prepared for both mock and real API data providers.

## Backend State
Backend foundation exists but is still light. The next main implementation step is to build a unified dashboard API response and connect the frontend with `VITE_DATA_PROVIDER=api`.

## Frontend Data Architecture
- `src/features/dashboard/useDashboardData.js` handles page-level data loading
- `src/services/dashboardDataService.js` selects the provider
- `src/services/dashboardMockProvider.js` returns mock dashboard data
- `src/services/dashboardApiProvider.js` is ready for real backend integration
- `src/services/contracts.js` defines the expected data shape

## Recommended Immediate Next Steps
1. Create a backend `GET /api/dashboard` endpoint
2. Return dashboard payload matching frontend contract
3. Switch frontend env to `VITE_DATA_PROVIDER=api`
4. Add real filtering and search logic for news feed
5. Add charts library for production-grade visualization

## Known Limitations
- data is still mock-driven in the frontend
- filters and search are UI-only right now
- charts are visual placeholders, not real chart components
- backend data contracts are not fully implemented yet
- authentication and role-based access are not added

## Extension Points
- replace placeholder charts with Recharts or ECharts
- add polling or websocket updates for live monitoring
- connect ranking logic to backend scoring engine
- add detailed drill-down pages for news items and providers
- add alert acknowledgement workflow
