function NewsFeedToolbar({
  filters,
  onFilterChange,
  sourceOptions = [],
  resultCount = 0,
  totalCount = 0,
}) {
  return (
    <div className="news-toolbar">
      <div className="toolbar-search-group">
        <input
          type="search"
          className="toolbar-search-input"
          placeholder="Search headlines, sources, assets"
          value={filters.search}
          onChange={(event) => onFilterChange('search', event.target.value)}
        />
        <span className="toolbar-result-count">
          Showing {resultCount} of {totalCount}
        </span>
      </div>

      <div className="toolbar-filters">
        <select value={filters.source} onChange={(event) => onFilterChange('source', event.target.value)}>
          <option value="all">All Sources</option>
          {sourceOptions.map((source) => (
            <option key={source} value={source}>{source}</option>
          ))}
        </select>

        <select value={filters.sentiment} onChange={(event) => onFilterChange('sentiment', event.target.value)}>
          <option value="all">All Sentiment</option>
          <option value="Positive">Positive</option>
          <option value="Neutral">Neutral</option>
          <option value="Negative">Negative</option>
        </select>

        <select value={filters.status} onChange={(event) => onFilterChange('status', event.target.value)}>
          <option value="all">All Status</option>
          <option value="Processed">Processed</option>
          <option value="Ranked">Ranked</option>
          <option value="Caution">Caution</option>
        </select>

        <select value={filters.sort} onChange={(event) => onFilterChange('sort', event.target.value)}>
          <option value="latest">Sort: Latest</option>
          <option value="impact">Sort: Highest Impact</option>
          <option value="rank">Sort: Highest Rank</option>
          <option value="source">Sort: Source A-Z</option>
        </select>
      </div>
    </div>
  )
}

export default NewsFeedToolbar
