function RankingInsightCards({ items }) {
  return (
    <div className="ranking-insight-grid">
      {items.map((item) => (
        <article key={item.id} className="logic-card card-lite ranking-card">
          <div className="ranking-card-head">
            <div>
              <span className="small-label">Rank #{item.position}</span>
              <strong>{item.finalRankingScore}</strong>
            </div>
            <span className="logic-meta">{item.sentimentLabel}</span>
          </div>
          <h4>{item.title}</h4>
          <p>{item.reason}</p>
          <div className="score-pill-grid">
            <span>Recency {item.recencyScore}</span>
            <span>Credibility {item.sourceCredibilityScore}</span>
            <span>Relevance {item.marketRelevanceScore}</span>
            <span>Sentiment {item.sentimentWeight}</span>
            <span>Volatility {item.volatilityImpactScore}</span>
          </div>
        </article>
      ))}
    </div>
  )
}

export default RankingInsightCards
