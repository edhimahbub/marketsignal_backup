function clampScore(score) {
  return Math.max(0, Math.min(100, Number(score) || 0))
}

function getLabelTone(score) {
  if (score <= 24) return { label: 'Extreme Fear', color: '#f87171' }
  if (score <= 44) return { label: 'Fear', color: '#fbbf24' }
  if (score <= 55) return { label: 'Neutral', color: '#94a3b8' }
  if (score <= 74) return { label: 'Greed', color: '#34d399' }
  return { label: 'Extreme Greed', color: '#10b981' }
}

function polarToCartesian(cx, cy, r, angleDeg) {
  const angle = (angleDeg - 90) * (Math.PI / 180)
  return {
    x: cx + r * Math.cos(angle),
    y: cy + r * Math.sin(angle),
  }
}

function describeArc(cx, cy, r, startAngle, endAngle) {
  const start = polarToCartesian(cx, cy, r, endAngle)
  const end = polarToCartesian(cx, cy, r, startAngle)
  const largeArcFlag = endAngle - startAngle <= 180 ? 0 : 1
  return `M ${start.x} ${start.y} A ${r} ${r} 0 ${largeArcFlag} 0 ${end.x} ${end.y}`
}

function getNeedlePoint(score, cx, cy, r) {
  const angle = -90 + (clampScore(score) / 100) * 180
  const tip = polarToCartesian(cx, cy, r, angle)
  return { angle, tip }
}

function FearGreedGauge({ score = 50, label, indicators = [], calculatedAt }) {
  const normalizedScore = clampScore(score)
  const activeState = label
    ? { label, color: getLabelTone(normalizedScore).color }
    : getLabelTone(normalizedScore)

  const cx = 220
  const cy = 220
  const r = 160
  const needle = getNeedlePoint(normalizedScore, cx, cy, 108)

  const segments = [
    { start: 0, end: 20, color: '#172033', text: 'EXTREME\nFEAR', textX: 65, textY: 174 },
    { start: 20, end: 40, color: '#22314a', text: 'FEAR', textX: 132, textY: 98 },
    { start: 40, end: 60, color: '#334155', text: 'NEUTRAL', textX: 220, textY: 64 },
    { start: 60, end: 80, color: '#0f766e', text: 'GREED', textX: 312, textY: 98 },
    { start: 80, end: 100, color: '#065f46', text: 'EXTREME\nGREED', textX: 370, textY: 174 },
  ]

  return (
    <div className="fear-greed-card-dark">
      <div className="fear-greed-layout-dark">
        <div className="fear-greed-left-dark">
          <div className="fear-greed-current-state">
            <span className="small-label">Current Market Mood</span>
            <div className="fear-greed-state-row">
              <strong style={{ color: activeState.color }}>{activeState.label}</strong>
            </div>
          </div>

          <div className="fear-greed-svg-wrap">
            <svg viewBox="0 0 440 250" className="fear-greed-svg" role="img" aria-label="Fear and Greed gauge">
              {segments.map((segment) => {
                const startAngle = -90 + (segment.start / 100) * 180
                const endAngle = -90 + (segment.end / 100) * 180

                return (
                  <g key={`${segment.start}-${segment.end}`}>
                    <path
                      d={describeArc(cx, cy, r, startAngle, endAngle)}
                      stroke={segment.color}
                      strokeWidth="64"
                      fill="none"
                      strokeLinecap="butt"
                    />
                  </g>
                )
              })}

              <path
                d={describeArc(cx, cy, 112, -90, 90)}
                stroke="rgba(148, 163, 184, 0.30)"
                strokeWidth="2"
                fill="none"
                strokeDasharray="1 13"
                strokeLinecap="round"
              />

              <line
                x1="220"
                y1="220"
                x2={needle.tip.x}
                y2={needle.tip.y}
                stroke="#f8fafc"
                strokeWidth="7"
                strokeLinecap="round"
              />
              <circle cx="220" cy="220" r="40" fill="#64748b" />
              <circle cx="220" cy="220" r="6" fill="#64748b" />

              <text x="96" y="215" className="fear-greed-tick-dark">0</text>
              <text x="132" y="135" className="fear-greed-tick-dark">25</text>
              <text x="214" y="105" className="fear-greed-tick-dark">50</text>
              <text x="300" y="140" className="fear-greed-tick-dark">75</text>
              <text x="330" y="215" className="fear-greed-tick-dark">100</text>

              {segments.map((segment) => (
                <text
                key={`${segment.start}-${segment.end}-${segment.text}`}
                x={segment.textX}
                y={segment.textY}
                className="fear-greed-band-label-dark"
                textAnchor="middle"
                >
                {segment.text.split('\n').map((line, index) => (
                <tspan
                key={`${segment.text}-${index}`}
                x={segment.textX}
                dy={index === 0 ? 0 : 12}
                >
                {line}
                </tspan>
                ))}
                </text> 
              ))}

              <text x="220" y="228" textAnchor="middle" className="fear-greed-main-score-dark">
                {Math.round(normalizedScore)}
              </text>
            </svg>
          </div>

          <div className="fear-greed-footer-note-dark">
            <span>Last updated {calculatedAt ? new Date(calculatedAt).toLocaleString() : 'N/A'}</span>
          </div>
        </div>

        <div className="fear-greed-right-dark">
          <div className="fear-greed-indicators-dark">
            {indicators.map((item) => (
              <div key={item.name} className="fear-greed-indicator-dark">
                <div className="fear-greed-indicator-top-dark">
                  <strong>{item.name}</strong>
                  <span>{Math.round(item.value)}</span>
                </div>
                <p>{item.description}</p>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}

export default FearGreedGauge
