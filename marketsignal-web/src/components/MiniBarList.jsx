function MiniBarList({ items, valueSuffix = '' }) {
  return (
    <div className="mini-bar-list">
      {items.map((item) => (
        <div key={item.label} className="mini-bar-item">
          <div className="mini-bar-head">
            <strong>{item.label}</strong>
            <span>{item.value}{valueSuffix}</span>
          </div>
          <div className="mini-bar-track">
            <div className="mini-bar-fill" style={{ width: `${item.percent}%` }} />
          </div>
        </div>
      ))}
    </div>
  )
}

export default MiniBarList
