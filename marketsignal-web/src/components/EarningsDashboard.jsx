import SectionCard from './SectionCard'
import StatCard from './StatCard'
import StatePanel from './StatePanel'
import StatusBadge from './StatusBadge'

function formatNumber(value) {
  if (value === null || value === undefined || value === '') {
    return '-'
  }

  return Number(value).toLocaleString(undefined, {
    maximumFractionDigits: 2,
  })
}

function formatMoney(value) {
  if (value === null || value === undefined || value === '') {
    return '-'
  }

  const numberValue = Number(value)

  if (Math.abs(numberValue) >= 1_000_000_000) {
    return `$${(numberValue / 1_000_000_000).toFixed(2)}B`
  }

  if (Math.abs(numberValue) >= 1_000_000) {
    return `$${(numberValue / 1_000_000).toFixed(2)}M`
  }

  return `$${numberValue.toLocaleString(undefined, { maximumFractionDigits: 2 })}`
}

function getResultTone(resultLabel) {
  if (resultLabel === 'Beat' || resultLabel === 'Bullish') return 'success'
  if (resultLabel === 'Miss' || resultLabel === 'Bearish') return 'danger'
  if (resultLabel === 'Mixed') return 'warning'
  return 'neutral'
}
function EarningsTable({ title, subtitle, items, emptyTitle, emptyMessage, mode }) {
  return (
    <SectionCard title={title} subtitle={subtitle}>
      {items.length > 0 ? (
        <div className="earnings-table-wrap">
          <table className="earnings-table">
            <thead>
              <tr>
                <th>Symbol</th>
                <th>Company</th>
                <th>Report Date</th>
                <th>EPS</th>
                <th>Revenue</th>
                <th>Result</th>
                <th>Impact</th>
                <th>Source</th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={item.id}>
                  <td>
                    <strong>{item.symbol}</strong>
                    <span>{item.timeOfDay}</span>
                  </td>
                  <td>{item.companyName}</td>
                  <td>{item.reportDate}</td>
                  <td>
                    {mode === 'reported'
                      ? `${formatNumber(item.epsActual)} / est ${formatNumber(item.epsEstimate)}`
                      : `est ${formatNumber(item.epsEstimate)}`}
                  </td>
                  <td>
                    {mode === 'reported'
                      ? `${formatMoney(item.revenueActual)} / est ${formatMoney(item.revenueEstimate)}`
                      : `est ${formatMoney(item.revenueEstimate)}`}
                  </td>
                  <td>
                    <StatusBadge label={item.resultLabel} tone={getResultTone(item.resultLabel)} />
                    <span className="earnings-bias">{item.marketBias}</span>
                  </td>
                  <td>
                    <span className="earnings-impact">{item.importanceScore}</span>
                  </td>
                  <td>{item.sourceName}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <StatePanel title={emptyTitle} message={emptyMessage} tone="warning" />
      )}
    </SectionCard>
  )
}
function EarningsSurpriseList({ items }) {
  return (
    <SectionCard
      title="Biggest Earnings Surprises"
      subtitle="Reported companies sorted by absolute surprise percentage"
    >
      {items.length > 0 ? (
        <div className="mini-list">
          {items.map((item) => (
            <div key={item.id} className="mini-row stacked-row">
              <div>
                <strong>{item.symbol} - {item.companyName}</strong>
                <p>
                  EPS {formatNumber(item.epsActual)} vs {formatNumber(item.epsEstimate)}
                  {' '}· Revenue {formatMoney(item.revenueActual)} vs {formatMoney(item.revenueEstimate)}
                </p>
              </div>
              <div className="monitor-inline">
                <StatusBadge label={item.resultLabel} tone={getResultTone(item.resultLabel)} />
                <span className="monitor-metric">
                  {item.surprisePercent === null || item.surprisePercent === undefined
                    ? 'No surprise'
                    : `${Number(item.surprisePercent).toFixed(2)}%`}
                </span>
              </div>
            </div>
          ))}
        </div>
      ) : (
        <StatePanel
          title="No reported surprises"
          message="Surprise ranking will appear after reported earnings data arrives."
          tone="warning"
        />
      )}
    </SectionCard>
  )
}

function EarningsDashboard({ data, loading, error, onRefresh }) {
  if (loading) {
    return (
      <StatePanel
        title="Loading earnings"
        message="Fetching earnings calendar and reported results."
        tone="neutral"
      />
    )
  }

  if (error) {
    return <StatePanel title="Earnings load failed" message={error} tone="danger" />
  }

  const summary = data?.summary ?? {}
  const upcoming = data?.upcoming ?? []
  const reported = data?.reported ?? []
  const topSurprises = data?.topSurprises ?? []

  const summaryCards = [
    {
      label: 'Earnings Today',
      value: summary.todayCount ?? 0,
      change: 'Scheduled or reported today',
      tone: 'info',
    },
    {
      label: 'Upcoming',
      value: summary.upcomingCount ?? upcoming.length,
      change: 'Next earnings events',
      tone: 'warning',
    },
    {
      label: 'Reported',
      value: summary.reportedCount ?? reported.length,
      change: 'Results with actuals',
      tone: 'success',
    },
    {
      label: 'High Impact',
      value: summary.highImpactCount ?? 0,
      change: 'Importance score 80+',
      tone: 'danger',
    },
  ]

  return (
    <div className="dashboard-stack">
      <section className="stats-grid earnings-summary-grid">
        {summaryCards.map((card) => <StatCard key={card.label} {...card} />)}
      </section>

      <div className="earnings-actions">
        <button type="button" className="ghost-btn" onClick={onRefresh}>
          Refresh earnings
        </button>
      </div>

      <div className="earnings-grid">
        <EarningsTable
          title="Upcoming Earnings"
          subtitle="Calendar events from FMP/Finnhub with EPS and revenue estimates"
          items={upcoming}
          emptyTitle="No upcoming earnings"
          emptyMessage="No upcoming earnings were returned for the selected backend window."
          mode="upcoming"
        />

        <EarningsSurpriseList items={topSurprises} />
      </div>

      <EarningsTable
        title="Reported Earnings"
        subtitle="Actual EPS/revenue compared with market estimates"
        items={reported}
        emptyTitle="No reported earnings"
        emptyMessage="Reported earnings will appear after actual EPS or revenue data is available."
        mode="reported"
      />
    </div>
  )
}

export default EarningsDashboard
