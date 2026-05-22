const navItems = [
  { label: 'Dashboard', targetId: 'dashboard-overview' },
  { label: 'News Feed', targetId: 'news-feed-section' },
  { label: 'Earnings', targetId: 'earnings-section' },
  { label: 'Economic Calendar', targetId: 'economic-calendar-section' },
  { label: 'Fear & Greed', targetId: 'fear-greed-section' },
  { label: 'Analytics', targetId: 'analytics-section' },
]

function Sidebar({ activeSection = 'dashboard-overview', onSectionChange }) {
  return (
    <aside className="sidebar">
      <div className="brand-block">
        <span className="brand-kicker">MarketSignal</span>
        <h1>Admin Panel</h1>
        <p>News trading dashboard foundation</p>
      </div>

      <nav className="sidebar-nav">
        {navItems.map((item) => (
          <button
            key={item.label}
            type="button"
            className={`nav-item ${activeSection === item.targetId ? 'active' : ''}`}
            onClick={() => onSectionChange?.(item.targetId)}
          >
            <span className="nav-dot" />
            {item.label}
          </button>
        ))}
      </nav>

      <div className="sidebar-footer card-lite">
        <p className="small-label">Environment</p><br />
        <strong>Development</strong><br />
        <span>Live dashboard navigation enabled</span>
      </div>
    </aside>
  )
}

export default Sidebar
