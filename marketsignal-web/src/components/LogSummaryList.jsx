function LogSummaryList({ logs }) {
  return (
    <div className="log-list">
      {logs.map((log) => (
        <div key={log.id} className="log-row">
          <div>
            <strong>{log.source}</strong>
            <p>{log.message}</p>
          </div>
          <span>{log.time}</span>
        </div>
      ))}
    </div>
  )
}

export default LogSummaryList
