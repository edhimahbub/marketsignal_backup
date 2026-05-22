function RankingBreakdownTable({ items }) {
  return (
    <div className="table-wrap">
      <table className="monitor-table ranking-table">
        <thead>
          <tr>
            <th>News Item</th>
            <th>Recency</th>
            <th>Credibility</th>
            <th>Asset Relevance</th>
            <th>Sentiment</th>
            <th>Move Potential</th>
            <th>Trade Score</th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.id}>
              <td>
                <div className="provider-cell">
                  <strong>{item.title}</strong>
                  <span>{item.reason}</span>
                </div>
              </td>
              <td>{item.recencyScore}</td>
              <td>{item.sourceCredibilityScore}</td>
              <td>{item.marketRelevanceScore}</td>
              <td>{item.sentimentWeight}</td>
              <td>{item.volatilityImpactScore}</td>
              <td>
                <strong>{item.finalRankingScore}</strong>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default RankingBreakdownTable
