const sectionLabels = {
  'dashboard-overview': 'Overview',
  'news-feed-section': 'News Feed',
  'economic-calendar-section': 'Economic Calendar',
  'api-monitor-section': 'API Monitor',
  'ranking-engine-section': 'Ranking Engine',
  'system-status-section': 'System Status',
  'analytics-section': 'Analytics',
}

function Topbar({ activeSection = 'dashboard-overview', globalSearch = '', onGlobalSearchChange }) {
  return (
    <header className="topbar">
      <div>
        <p className="small-label">{sectionLabels[activeSection] || 'Overview'}</p>
        <h2>News trading command center</h2>
      </div>

      <div className="topbar-actions">
        <input
          type="search"
          className="search-box"
          placeholder="Search news, APIs, metrics"
          value={globalSearch}
          onChange={(event) => onGlobalSearchChange?.(event.target.value)}
        />
        <button type="button" className="primary-btn">New Watchlist</button>
      </div>
    </header>
  )
}

export default Topbar
