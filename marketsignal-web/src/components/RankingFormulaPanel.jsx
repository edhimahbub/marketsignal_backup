function RankingFormulaPanel({ formula }) {
  return (
    <div className="ranking-formula card-lite">
      <span className="small-label">Formula Summary</span>
      <strong>{formula.title}</strong>
      <p>{formula.description}</p>
      <div className="formula-line">{formula.expression}</div>
    </div>
  )
}

export default RankingFormulaPanel
