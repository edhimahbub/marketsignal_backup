function StatCard({ label, value, change, tone = 'default' }) {
  return (
    <article className={`stat-card tone-${tone}`}>
      <span className="small-label">{label}</span>
      <strong>{value}</strong>
      <p>{change}</p>
    </article>
  )
}

export default StatCard
