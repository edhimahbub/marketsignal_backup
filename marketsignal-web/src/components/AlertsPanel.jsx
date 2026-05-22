import StatusBadge from './StatusBadge'

function AlertsPanel({ alerts }) {
  return (
    <div className="alerts-list">
      {alerts.map((alert) => (
        <div key={alert.id} className="alert-item card-lite">
          <div className="alert-head">
            <strong>{alert.title}</strong>
            <StatusBadge label={alert.level} tone={alert.tone} />
          </div>
          <p>{alert.message}</p>
          <span className="small-label">{alert.time}</span>
        </div>
      ))}
    </div>
  )
}

export default AlertsPanel
