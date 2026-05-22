function StatePanel({ title, message, tone = 'neutral' }) {
  return (
    <div className={`state-panel tone-${tone}`}>
      <strong>{title}</strong>
      <p>{message}</p>
    </div>
  )
}

export default StatePanel
