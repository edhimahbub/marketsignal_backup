import StatusBadge from './StatusBadge'

function resolveTone(status) {
  if (status === 'Healthy') return 'success'
  if (status === 'Delayed') return 'warning'
  if (status === 'Failed') return 'danger'
  return 'neutral'
}

function ApiProvidersTable({ providers }) {
  return (
    <div className="table-wrap">
      <table className="monitor-table">
        <thead>
          <tr>
            <th>Provider</th>
            <th>Health</th>
            <th>Response</th>
            <th>Last Sync</th>
            <th>Success</th>
            <th>Failures</th>
            <th>Ingestion</th>
          </tr>
        </thead>
        <tbody>
          {providers.map((provider) => (
            <tr key={provider.name}>
              <td>
                <div className="provider-cell">
                  <strong>{provider.name}</strong>
                  <span>{provider.endpoint}</span>
                </div>
              </td>
              <td>
                <StatusBadge label={provider.health} tone={resolveTone(provider.health)} />
              </td>
              <td>{provider.responseTime}</td>
              <td>{provider.lastSync}</td>
              <td>{provider.successCount}</td>
              <td>{provider.failureCount}</td>
              <td>
                <StatusBadge label={provider.ingestionState} tone={provider.ingestionTone} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default ApiProvidersTable
