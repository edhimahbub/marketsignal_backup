function SectionCard({ title, subtitle, children, actionText, onAction }) {
  return (
    <section className="panel-card">
      <div className="panel-head">
        <div>
          <p className="small-label">{subtitle}</p>
          <h3>{title}</h3>
        </div>
        {actionText ? <button type="button" className="ghost-btn" onClick={onAction}>{actionText}</button> : null}
      </div>
      {children}
    </section>
  )
}

export default SectionCard
