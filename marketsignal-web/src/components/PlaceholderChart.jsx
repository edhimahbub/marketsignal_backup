function PlaceholderChart({ title, values = [] }) {
  return (
    <div className="placeholder-chart" aria-label={title}>
      <div className="chart-bars">
        {values.map((value, index) => (
          <span key={`${title}-${index}`} style={{ height: `${value}%` }} />
        ))}
      </div>
    </div>
  )
}

export default PlaceholderChart
