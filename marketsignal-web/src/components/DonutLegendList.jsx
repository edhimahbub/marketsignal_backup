function DonutLegendList({ items }) {
  return (
    <div className="donut-legend-list">
      {items.map((item) => (
        <div key={item.label} className="donut-legend-item">
          <div className="legend-left">
            <span className="legend-dot" style={{ background: item.color }} />
            <strong>{item.label}</strong>
          </div>
          <span>{item.value}%</span>
        </div>
      ))}
    </div>
  )
}

export default DonutLegendList
