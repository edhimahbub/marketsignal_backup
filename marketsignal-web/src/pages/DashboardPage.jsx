import { useMemo, useState } from 'react'
import AlertsPanel from '../components/AlertsPanel'
import AnalyticsSummaryGrid from '../components/AnalyticsSummaryGrid'
import ApiProvidersTable from '../components/ApiProvidersTable'
import DonutLegendList from '../components/DonutLegendList'
import EarningsDashboard from '../components/EarningsDashboard'
import FearGreedGauge from '../components/FearGreedGauge'
import LogSummaryList from '../components/LogSummaryList'
import MiniBarList from '../components/MiniBarList'
import NewsFeedTable from '../components/NewsFeedTable'
import NewsFeedToolbar from '../components/NewsFeedToolbar'
import PlaceholderChart from '../components/PlaceholderChart'
import RankingBreakdownTable from '../components/RankingBreakdownTable'
import RankingFormulaPanel from '../components/RankingFormulaPanel'
import RankingInsightCards from '../components/RankingInsightCards'
import SectionCard from '../components/SectionCard'
import SocialSentimentChart from '../components/SocialSentimentChart'
import StatCard from '../components/StatCard'
import StatePanel from '../components/StatePanel'
import StatusBadge from '../components/StatusBadge'
import SystemServicesTable from '../components/SystemServicesTable'
import { useDashboardData, useDashboardNews, useEarningsData, useEconomicCalendar, useSocialSentiment } from '../features/dashboard/useDashboardData'


function getStatusTone(status) {
  if (status === 'Healthy') return 'success'
  if (status === 'Delayed') return 'warning'
  if (status === 'Failed') return 'danger'
  return 'neutral'
}

function formatMacroValue(value, units) {
  if (value === null || value === undefined) return '-'
  const numericValue = Number(value)
  const displayValue = Number.isFinite(numericValue) ? numericValue.toLocaleString(undefined, { maximumFractionDigits: 4 }) : value
  return units ? `${displayValue} ${units}` : displayValue
}

function DashboardPage({ activeSection = 'dashboard-overview', globalSearch = '' }) {
  const enableLegacyModules = import.meta.env.VITE_ENABLE_LEGACY_MODULES === 'true'
  const { data, loading, refreshing, error, lastUpdated, refresh } = useDashboardData()
  const [filters, setFilters] = useState({
    search: '',
    source: 'all',
    sentiment: 'all',
    status: 'all',
    sort: 'latest',
  })
  const [newsPage, setNewsPage] = useState(1)
  const [selectedSource, setSelectedSource] = useState('twitter')
  const [selectedTimeframe, setSelectedTimeframe] = useState('1d')
  const newsQuery = useMemo(() => ({
    search: filters.search,
    source: filters.source,
    sentiment: filters.sentiment,
    status: filters.status,
    sort: filters.sort,
    page: newsPage,
    pageSize: 20,
    ...(globalSearch ? { search: globalSearch } : {}),
  }), [filters, globalSearch, newsPage])
  const {
    items: serverNewsFeedItems,
    totalCount: serverNewsTotalCount,
    totalPages: serverNewsTotalPages,
    page: serverNewsPage,
    loading: newsLoading,
    error: newsError,
    refresh: refreshNews,
  } = useDashboardNews(newsQuery)

  const socialSentimentQuery = useMemo(() => ({
    source: selectedSource,
    timeframe: selectedTimeframe,
  }), [selectedSource, selectedTimeframe])

  const {
    items: socialSentimentItems,
    loading: socialSentimentLoading,
    error: socialSentimentError,
  } = useSocialSentiment(socialSentimentQuery)

  const {
    data: earningsData,
    loading: earningsLoading,
    error: earningsError,
    refresh: refreshEarnings,
  } = useEarningsData()

  const {
    items: economicEvents,
    loading: economicCalendarLoading,
    error: economicCalendarError,
    refresh: refreshEconomicCalendar,
  } = useEconomicCalendar()

  const {
    summaryStats = [],
    newsFeedItems = [],
    apiStatusItems = [],
    apiMonitoringSummary = [],
    apiProviders = [],
    rankingFormula = null,
    rankingBreakdownItems = [],
    rankingLogicItems = [],
    systemStatusSummary = [],
    systemServices = [],
    activeAlerts = [],
    logSummaryItems = [],
    analyticsSummary = [],
    sourceWiseCounts = [],
    sentimentDistribution = [],
    topImpactedAssets = [],
    rankingDistribution = [],
    systemHealthItems = [],
    chartSummary = null,
    fearGreedIndex = null,
  } = data ?? {}

  const effectiveNewsFeedItems = serverNewsFeedItems.length > 0 || !newsLoading
    ? serverNewsFeedItems
    : newsFeedItems

  const sourceOptions = useMemo(() => {
  const aggregatedSources = (sourceWiseCounts ?? [])
  .map((item) => item.label)
  .filter(Boolean)

  const visibleSources = effectiveNewsFeedItems
  .map((item) => item.source)
  .filter(Boolean)

  return [...new Set([...aggregatedSources, ...visibleSources])]
  .sort((a, b) => a.localeCompare(b))
  }, [sourceWiseCounts, effectiveNewsFeedItems])

  function handleFilterChange(key, value) {
    setNewsPage(1)
    setFilters((current) => ({ ...current, [key]: value }))
  }

  const lastUpdatedLabel = lastUpdated
    ? lastUpdated.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })
    : 'Waiting for first refresh'

  if (loading) {
    return <StatePanel title="Loading dashboard" message="Fetching dashboard modules and preparing monitoring data." tone="neutral" />
  }

  if (error) {
    return <StatePanel title="Dashboard load failed" message={error} tone="danger" />
  }

  if (!data) {
    return <StatePanel title="No dashboard data" message="No modules are available yet. Check provider configuration or API responses." tone="warning" />
  }

  const shouldShowSection = (sectionId) => activeSection === 'dashboard-overview' || activeSection === sectionId

  return (
    <div className="dashboard-stack">
      {activeSection === 'dashboard-overview' ? (
        <section id="dashboard-overview" className="stats-grid dashboard-anchor-section">
        {summaryStats.length > 0 ? (
          summaryStats.map((card) => <StatCard key={card.label} {...card} />)
        ) : (
          <StatePanel title="No summary metrics" message="Summary cards will appear when data becomes available." tone="warning" />
        )}
        </section>
      ) : null}
      
      

      {shouldShowSection('news-feed-section') ? (
        <section id="news-feed-section" className="primary-grid news-module-grid news-module-grid-single dashboard-anchor-section">
        <SectionCard title="Incoming News Feed" subtitle={`Search, filter, and monitor incoming items. Last updated ${lastUpdatedLabel}${refreshing ? ' · refreshing...' : ''}`} actionText="Refresh now" onAction={() => { refresh(); refreshNews(); }}>
          <div className="dashboard-stack inner-stack">
            <NewsFeedToolbar
              filters={filters}
              onFilterChange={handleFilterChange}
              sourceOptions={sourceOptions}
              resultCount={effectiveNewsFeedItems.length}
              totalCount={serverNewsTotalCount || effectiveNewsFeedItems.length}
            />
            {newsLoading ? (
              <StatePanel title="Loading news feed" message="Applying live filters and fetching the latest news page." tone="neutral" />
            ) : newsError ? (
              <StatePanel title="News feed load failed" message={newsError} tone="danger" />
            ) : effectiveNewsFeedItems.length > 0 ? (
              <>
                <NewsFeedTable items={effectiveNewsFeedItems} />
                <div className="news-pagination">
                  <button
                    type="button"
                    className="ghost-btn"
                    onClick={() => setNewsPage((current) => Math.max(current - 1, 1))}
                    disabled={serverNewsPage <= 1 || newsLoading}
                  >
                    Previous
                  </button>
                  <span className="news-pagination-status">
                    Page {serverNewsPage} of {serverNewsTotalPages || 1}
                  </span>
                  <button
                    type="button"
                    className="ghost-btn"
                    onClick={() => setNewsPage((current) => Math.min(current + 1, serverNewsTotalPages || current + 1))}
                    disabled={serverNewsTotalPages === 0 || serverNewsPage >= serverNewsTotalPages || newsLoading}
                  >
                    Next
                  </button>
                </div>
              </>
            ) : (
              <StatePanel title="No matching news" message="Try changing filters or wait for the next live refresh." tone="warning" />
            )}
          </div>
        </SectionCard>
        </section>
      ) : null}

      {shouldShowSection('fear-greed-section') ? (
        <div id="fear-greed-section" className="dashboard-anchor-section">
        <SectionCard
        title="Fear & Greed Style Index"
        subtitle="Composite market mood index based on live sentiment, ranking, impact, momentum, and breadth"
        >
        {fearGreedIndex ? (
        <FearGreedGauge {...fearGreedIndex} />
        ) : (
        <StatePanel
        title="No fear and greed index"
        message="Fear and greed index data is not available yet."
        tone="warning"
        />
        )}
        </SectionCard>
        </div>
      ) : null}

      {shouldShowSection('earnings-section') ? (
        <div id="earnings-section" className="dashboard-anchor-section">
          <div className="earnings-section-head">
            <div>
              <span className="small-label">Earnings Import</span>
              <h3>FMP/Finnhub Earnings</h3>
              <p>Calendar events and reported EPS/revenue results.</p>
            </div>
            <button type="button" className="ghost-btn" onClick={() => { refresh(); refreshNews(); refreshEarnings(); }}>
              Refresh dashboard
            </button>
          </div>
            <EarningsDashboard
              data={earningsData}
              loading={earningsLoading}
              error={earningsError}
              onRefresh={() => { refreshEarnings(); refreshNews(); }}
            />
        </div>
      ) : null}

      {shouldShowSection('economic-calendar-section') ? (
        <section id="economic-calendar-section" className="dashboard-anchor-section">
        <SectionCard title="Economic Calendar" subtitle="FRED macro releases tracked by the backend scheduler" actionText="Refresh" onAction={refreshEconomicCalendar}>
          <div className="dashboard-stack inner-stack">
            {economicCalendarLoading ? (
              <StatePanel title="Loading economic calendar" message="Fetching latest FRED macro events." tone="neutral" />
            ) : economicCalendarError ? (
              <StatePanel title="Economic calendar load failed" message={economicCalendarError} tone="danger" />
            ) : economicEvents.length > 0 ? (
              <>
                <section className="monitor-summary-grid">
                  {economicEvents.slice(0, 3).map((event) => (
                    <StatCard
                      key={event.id}
                      label={event.eventName}
                      value={formatMacroValue(event.latestValue, event.units)}
                      change={`${event.impactLevel} impact · ${event.observationDateLabel}`}
                      tone={event.impactLevel === 'High' ? 'warning' : 'info'}
                    />
                  ))}
                </section>
                <div className="economic-table-wrap">
                  <table className="economic-table">
                    <thead>
                      <tr>
                        <th>Event</th>
                        <th>Latest</th>
                        <th>Previous</th>
                        <th>Change</th>
                        <th>Impact</th>
                        <th>Market bias</th>
                        <th>Checked</th>
                      </tr>
                    </thead>
                    <tbody>
                      {economicEvents.map((event) => (
                        <tr key={event.id}>
                          <td>
                            <strong>{event.eventName}</strong>
                            <span>{event.seriesId} · {event.category}</span>
                          </td>
                          <td>{formatMacroValue(event.latestValue, event.units)}</td>
                          <td>{formatMacroValue(event.previousValue, event.units)}</td>
                          <td>{formatMacroValue(event.changeValue, event.units)}</td>
                          <td><StatusBadge label={event.impactLevel} tone={event.impactLevel === 'High' ? 'warning' : 'neutral'} /></td>
                          <td>{event.marketBias}</td>
                          <td>{event.lastCheckedAtLabel}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            ) : (
              <StatePanel title="No economic events yet" message="Add the FRED API key and let the scheduler run once." tone="warning" />
            )}
          </div>
        </SectionCard>
        </section>
      ) : null}

      {enableLegacyModules && shouldShowSection('api-monitor-section') ? (
        <>
          <section id="api-monitor-section" className="primary-grid news-module-grid-secondary dashboard-anchor-section">
        <SectionCard title="API Snapshot" subtitle="Quick health view" actionText="Inspect">
          <div className="mini-list">
            {apiStatusItems.length > 0 ? (
              apiStatusItems.map((item) => (
                <div key={item.name} className="mini-row stacked-row">
                  <div>
                    <strong>{item.name}</strong>
                    <p>
                      {item.state} · Last checked {item.lastChecked}
                    </p>
                  </div>
                  <div className="monitor-inline">
                    <StatusBadge label={item.status} tone={getStatusTone(item.status)} />
                    <span className="monitor-metric">{item.responseTime}</span>
                    <span className="monitor-metric">{item.syncState}</span>
                  </div>
                </div>
              ))
            ) : (
              <StatePanel title="No API snapshot" message="API health items are not available." tone="warning" />
            )}
          </div>
        </SectionCard>
          </section>

          <div id="api-monitor-module" className="dashboard-anchor-section">
        <SectionCard title="API Monitoring Module" subtitle="Connected providers, health, sync, and ingestion state">
        <div className="dashboard-stack inner-stack">
          <section className="monitor-summary-grid">
            {apiMonitoringSummary.map((card) => (
              <StatCard key={card.label} {...card} />
            ))}
          </section>

          <section className="monitor-indicators-grid">
            <div className="card-lite monitor-indicator healthy">
              <span className="indicator-dot healthy-dot" />
              <div>
                <strong>Healthy providers</strong>
                <p>Fast responses, successful syncs, active ingestion loop.</p>
              </div>
            </div>
            <div className="card-lite monitor-indicator delayed">
              <span className="indicator-dot delayed-dot" />
              <div>
                <strong>Delayed providers</strong>
                <p>High latency or slow downstream processing detected.</p>
              </div>
            </div>
            <div className="card-lite monitor-indicator failed">
              <span className="indicator-dot failed-dot" />
              <div>
                <strong>Failed providers</strong>
                <p>Timeout, connection failure, or ingestion stop condition present.</p>
              </div>
            </div>
          </section>

          {apiProviders.length > 0 ? (
            <ApiProvidersTable providers={apiProviders} />
          ) : (
            <StatePanel title="No API providers" message="Provider-level monitoring data is unavailable." tone="warning" />
          )}
        </div>
        </SectionCard>
          </div>
        </>
      ) : null}

      {enableLegacyModules && shouldShowSection('ranking-engine-section') ? (
        <div id="ranking-engine-section" className="dashboard-anchor-section">
        <SectionCard title="Ranking Logic Module" subtitle="Transparent factor-wise scoring and final ranking explanation">
        <div className="dashboard-stack inner-stack">
          <div className="ranking-top-grid">
            {rankingFormula ? (
              <RankingFormulaPanel formula={rankingFormula} />
            ) : (
              <StatePanel title="No formula" message="Ranking formula metadata is missing." tone="warning" />
            )}

            <div className="logic-grid two-col compact-logic-grid">
              {rankingLogicItems.map((item) => (
                <div key={item.title} className="logic-card card-lite">
                  <strong>{item.title}</strong>
                  <p>{item.description}</p>
                  <span className="logic-meta">{item.meta}</span>
                </div>
              ))}
            </div>
          </div>

          {rankingBreakdownItems.length > 0 ? (
            <>
              <RankingInsightCards items={rankingBreakdownItems} />
              <RankingBreakdownTable items={rankingBreakdownItems} />
            </>
          ) : (
            <StatePanel title="No ranking data" message="Ranking breakdown items are not available." tone="warning" />
          )}
        </div>
        </SectionCard>
        </div>
      ) : null}

      {enableLegacyModules && shouldShowSection('system-status-section') ? (
        <div id="system-status-section" className="dashboard-anchor-section">
        <SectionCard title="System Status and Health Monitoring" subtitle="Operational state of engines, jobs, alerts, and runtime health">
        <div className="dashboard-stack inner-stack">
          <section className="monitor-summary-grid">
            {systemStatusSummary.map((card) => (
              <StatCard key={card.label} {...card} />
            ))}
          </section>

          <div className="system-module-grid">
            <SectionCard title="Service States" subtitle="Core engine and subsystem status">
              {systemServices.length > 0 ? (
                <SystemServicesTable services={systemServices} />
              ) : (
                <StatePanel title="No service data" message="System services are not available." tone="warning" />
              )}
            </SectionCard>

            <div className="dashboard-stack inner-stack">
              <SectionCard title="Active Alerts" subtitle="Current warnings and critical issues">
                {activeAlerts.length > 0 ? (
                  <AlertsPanel alerts={activeAlerts} />
                ) : (
                  <StatePanel title="No active alerts" message="There are no active alerts right now." tone="success" />
                )}
              </SectionCard>

              <SectionCard title="Log Summary" subtitle="Recent operational events">
                {logSummaryItems.length > 0 ? (
                  <LogSummaryList logs={logSummaryItems} />
                ) : (
                  <StatePanel title="No logs" message="Log summary is empty." tone="warning" />
                )}
              </SectionCard>
            </div>
          </div>

          <div className="status-grid three-col">
            {systemHealthItems.map((item) => (
              <div key={item.label} className="status-box card-lite">
                <span className="small-label">{item.label}</span>
                <strong>{item.value}</strong>
              </div>
            ))}
          </div>
        </div>
        </SectionCard>
        </div>
      ) : null}

      {shouldShowSection('analytics-section') ? (
        <div id="analytics-section" className="dashboard-anchor-section">
        <SectionCard title="Stats and Analytics" subtitle="High-level platform analytics for quick decision making">
        <div className="dashboard-stack inner-stack">
          <AnalyticsSummaryGrid items={analyticsSummary} />
          <div className="chart-grid analytics-chart-grid">
            <SectionCard title="News Volume Trend" subtitle="Daily intake pattern">
              <PlaceholderChart title="Analytics Volume Chart" values={chartSummary?.analyticsVolume || []} />
            </SectionCard>
            <SectionCard title="Processing Success Rate" subtitle="Pipeline success rate movement">
              <PlaceholderChart title="Analytics Success Chart" values={chartSummary?.analyticsSuccess || []} />
            </SectionCard>
          </div>
	  <SectionCard
 		title="Social Sentiment"
 		subtitle="Source-wise sentiment graph for trending assets"
 		>
 		{socialSentimentLoading ? (
 		<StatePanel
 		title="Loading social sentiment"
 		message="Fetching sentiment distribution from selected source."
 		tone="neutral"
 		/>
		) : socialSentimentError ? (
		<StatePanel
 		title="Social sentiment load failed"
 		message={socialSentimentError}
		tone="danger"
		/>
		) : socialSentimentItems.length > 0 ? (
		<SocialSentimentChart
 		items={socialSentimentItems}
 		selectedSource={selectedSource}
 		selectedTimeframe={selectedTimeframe}
 		onSourceChange={setSelectedSource}
 		onTimeframeChange={setSelectedTimeframe}
 		/>
 		) : (
 		<StatePanel
 		title="No social sentiment data"
 		message="No sentiment items found for the selected source and timeframe."
 		tone="warning"
 		/>
 		)}
	  </SectionCard>
          <div className="analytics-grid">
            <SectionCard title="Source-wise Count" subtitle="News volume by provider">
              {sourceWiseCounts.length > 0 ? (
                <MiniBarList items={sourceWiseCounts} />
              ) : (
                <StatePanel title="No source metrics" message="Source-wise counts are unavailable." tone="warning" />
              )}
            </SectionCard>

            <SectionCard title="Sentiment Distribution" subtitle="Positive, neutral, and negative split">
              <div className="sentiment-panel">
                <PlaceholderChart title="Sentiment Distribution" values={sentimentDistribution.map((item) => item.value)} />
                {sentimentDistribution.length > 0 ? (
                  <DonutLegendList items={sentimentDistribution} />
                ) : (
                  <StatePanel title="No sentiment split" message="Sentiment distribution is unavailable." tone="warning" />
                )}
              </div>
            </SectionCard>

            <SectionCard title="Top Impacted Assets" subtitle="Assets receiving the highest attention">
              {topImpactedAssets.length > 0 ? (
                <MiniBarList items={topImpactedAssets} />
              ) : (
                <StatePanel title="No asset data" message="Top impacted assets are unavailable." tone="warning" />
              )}
            </SectionCard>

            <SectionCard title="Ranking Distribution" subtitle="How news items are spread by score band">
              {rankingDistribution.length > 0 ? (
                <MiniBarList items={rankingDistribution} />
              ) : (
                <StatePanel title="No ranking distribution" message="Ranking distribution is unavailable." tone="warning" />
              )}
            </SectionCard>
          </div>

        </div>
        </SectionCard>
        </div>
      ) : null}
    </div>
  )
}

export default DashboardPage
