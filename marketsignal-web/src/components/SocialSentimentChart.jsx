import {
  ResponsiveContainer,
  BarChart,
  Bar,
  CartesianGrid,
  XAxis,
  YAxis,
  Tooltip,
  Legend,
} from 'recharts'

function SocialSentimentChart({
  items = [],
  selectedSource = 'truthsocial',
  selectedTimeframe = '1d',
  onSourceChange,
  onTimeframeChange,
}) {
  const chartData = items.map((item) => ({
    symbol: item.symbol,
    positive: item.positive,
    negative: item.negative,
    neutral: item.neutral,
    totalMentions: item.totalMentions,
  }))

  return (
    <div className="social-sentiment-card">
      <div className="social-sentiment-toolbar">
        <div>
          <span className="small-label">Sentiment intelligence</span>
          <h4>Social Sentiment Graph</h4>
        </div>

        <div className="social-sentiment-controls">
          <select
            value={selectedSource}
            onChange={(event) => onSourceChange?.(event.target.value)}
          >
            <option value="truthsocial">Truth Social</option>
            <option value="twitter">Twitter / X</option>
            <option value="alpaca">Alpaca News</option>
            <option value="reddit">Reddit</option>
          </select>

          <div className="timeframe-group">
            <button
              type="button"
              className={selectedTimeframe === '12h' ? 'active' : ''}
              onClick={() => onTimeframeChange?.('12h')}
            >
              12H
            </button>
            <button
              type="button"
              className={selectedTimeframe === '1d' ? 'active' : ''}
              onClick={() => onTimeframeChange?.('1d')}
            >
              1D
            </button>
            <button
              type="button"
              className={selectedTimeframe === '1w' ? 'active' : ''}
              onClick={() => onTimeframeChange?.('1w')}
            >
              1W
            </button>
          </div>
        </div>
      </div>

      <div className="social-chart-wrap">
        <ResponsiveContainer width="100%" height={360}>
          <BarChart data={chartData}>
            <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.12)" />
            <XAxis dataKey="symbol" stroke="#8ea3bb" />
            <YAxis stroke="#8ea3bb" />
            <Tooltip />
            <Legend />
            <Bar dataKey="positive" stackId="sentiment" fill="#22c55e" radius={[4, 4, 0, 0]} />
            <Bar dataKey="neutral" stackId="sentiment" fill="#94a3b8" radius={[4, 4, 0, 0]} />
            <Bar dataKey="negative" stackId="sentiment" fill="#f87171" radius={[4, 4, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </div>
    </div>
  )
}

export default SocialSentimentChart
