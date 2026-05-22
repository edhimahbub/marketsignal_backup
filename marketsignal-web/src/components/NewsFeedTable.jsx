import StatusBadge from './StatusBadge'

function getSentimentTone(sentiment) {
  if (sentiment === 'Positive') return 'success'
  if (sentiment === 'Negative') return 'danger'
  return 'neutral'
}

function getStatusTone(status) {
  if (status === 'Ranked') return 'success'
  if (status === 'Expired') return 'danger'
  if (status === 'Pending analyst review') return 'warning'
  return 'neutral'
}

function getTradeTone(actionTag) {
  if (actionTag === 'Tradeable') return 'success'
  if (actionTag === 'Watchlist' || actionTag === 'Caution') return 'warning'
  return 'neutral'
}

function getImpactTone(impact) {
  if (impact === 'High') return 'danger'
  if (impact === 'Medium') return 'warning'
  return 'neutral'
}

function NewsFeedTable({ items }) {
  return (
    <div className="table-wrap">
      <table className="monitor-table news-table">
        <thead>
          <tr>
            <th>Headline</th>
            <th>Source</th>
            <th>Published At</th>
            <th>Analyzed At</th>
            <th>TTL / Expiry</th>
            <th>Category</th>
            <th>Sentiment</th>
            <th>Impact</th>
            <th>Status</th>
            <th>Trade View</th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.id}>
              <td>
                <div className="provider-cell">
                  <strong>{item.title}</strong>
                  <span>{item.syncState}</span>
                </div>
              </td>
              <td>{item.source}</td>
              <td>{item.publishedAt}</td>
              <td>{item.analyzedAt}</td>
              <td>
                <div className="provider-cell">
                  <strong>{item.expiresAt}</strong>
                  <span>{item.ttlLabel}</span>
                </div>
              </td>
              <td>
                <div className="provider-cell">
                  <strong>{item.asset}</strong>
                  <span>{item.category}</span>
                </div>
              </td>
              <td>
                <StatusBadge label={item.sentiment} tone={getSentimentTone(item.sentiment)} />
              </td>
              <td>
                <StatusBadge label={item.impact} tone={getImpactTone(item.impact)} />
              </td>
              <td>
                <StatusBadge label={item.status} tone={getStatusTone(item.status)} />
              </td>
              <td>
                <div className="provider-cell">
                  <strong>{item.tradeScore}%</strong>
                  <span>
                    <StatusBadge label={item.tradeBias} tone={getTradeTone(item.actionTag)} />
                    {' '}
                    <StatusBadge label={item.actionTag} tone={getTradeTone(item.actionTag)} />
                  </span>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default NewsFeedTable
