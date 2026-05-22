import StatusBadge from './StatusBadge'

function getTone(status) {
  if (status === 'Running') return 'success'
  if (status === 'Idle') return 'neutral'
  if (status === 'Paused') return 'warning'
  if (status === 'Delayed') return 'warning'
  if (status === 'Failed') return 'danger'
  return 'neutral'
}

function SystemServicesTable({ services }) {
  return (
    <div className="table-wrap">
      <table className="monitor-table">
        <thead>
          <tr>
            <th>Service</th>
            <th>Status</th>
            <th>Last Successful Run</th>
            <th>Error Count</th>
            <th>Warning Count</th>
            <th>Summary</th>
          </tr>
        </thead>
        <tbody>
          {services.map((service) => (
            <tr key={service.name}>
              <td>
                <div className="provider-cell">
                  <strong>{service.name}</strong>
                  <span>{service.type}</span>
                </div>
              </td>
              <td>
                <StatusBadge label={service.status} tone={getTone(service.status)} />
              </td>
              <td>{service.lastSuccessfulRun}</td>
              <td>{service.errorCount}</td>
              <td>{service.warningCount}</td>
              <td>{service.summary}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default SystemServicesTable
