import StatCard from './StatCard'

function AnalyticsSummaryGrid({ items }) {
  return (
    <section className="analytics-summary-grid">
      {items.map((item) => (
        <StatCard key={item.label} {...item} />
      ))}
    </section>
  )
}

export default AnalyticsSummaryGrid
