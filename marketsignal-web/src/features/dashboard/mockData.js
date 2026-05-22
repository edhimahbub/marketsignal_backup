export const summaryStats = [
  {
    label: 'Total News Items',
    value: '248',
    change: '+18 in the last 24h',
    tone: 'info',
  },
  {
    label: 'Healthy APIs',
    value: '06/07',
    change: 'One source degraded',
    tone: 'success',
  },
  {
    label: 'Average Trade Score',
    value: '74%',
    change: '+6% vs yesterday',
    tone: 'warning',
  },
  {
    label: 'System Health',
    value: 'Stable',
    change: 'Sync loop active',
    tone: 'success',
  },
]

export const newsFeedItems = [
  {
    id: 1,
    title: 'Bangladesh Bank adjusts liquidity support guidance for commercial banks',
    source: 'Bangladesh Bank Circular',
    timestamp: '2026-04-21 14:10',
    asset: 'Banking Basket',
    category: 'Monetary Policy',
    sentiment: 'Neutral',
    relevanceScore: 88,
    tradeScore: 72,
    tradeBias: 'Neutral',
    actionTag: 'Watchlist',
    impact: 'Medium',
    status: 'Processed',
    syncState: 'Synced',
  },
  {
    id: 2,
    title: 'DSE-listed textile exporters gain on fresh EU order recovery reports',
    source: 'Market News BD',
    timestamp: '2026-04-21 13:54',
    asset: 'Textile Exporters',
    category: 'Export Sector',
    sentiment: 'Positive',
    relevanceScore: 91,
    tradeScore: 86,
    tradeBias: 'Long Bias',
    actionTag: 'Tradeable',
    impact: 'High',
    status: 'Ranked',
    syncState: 'Synced',
  },
  {
    id: 3,
    title: 'Energy regulator reviews gas allocation for industrial production zones',
    source: 'Energy Desk',
    timestamp: '2026-04-21 13:31',
    asset: 'Industrial Manufacturing',
    category: 'Energy Supply',
    sentiment: 'Neutral',
    relevanceScore: 82,
    tradeScore: 58,
    tradeBias: 'Neutral',
    actionTag: 'Caution',
    impact: 'Medium',
    status: 'Processed',
    syncState: 'Queued for remap',
  },
  {
    id: 4,
    title: 'Pharma sector sentiment rises after new export incentive discussion',
    source: 'Economic Daily',
    timestamp: '2026-04-21 12:58',
    asset: 'Pharma Index',
    category: 'Export Incentive',
    sentiment: 'Positive',
    relevanceScore: 86,
    tradeScore: 78,
    tradeBias: 'Long Bias',
    actionTag: 'Tradeable',
    impact: 'Medium',
    status: 'Processed',
    syncState: 'Synced',
  },
  {
    id: 5,
    title: 'Construction material stocks under watch after public infrastructure budget signals',
    source: 'Policy Monitor',
    timestamp: '2026-04-21 12:24',
    asset: 'Cement & Materials',
    category: 'Public Spending',
    sentiment: 'Positive',
    relevanceScore: 79,
    tradeScore: 69,
    tradeBias: 'Long Bias',
    actionTag: 'Watchlist',
    impact: 'Medium',
    status: 'Pending analyst review',
    syncState: 'Partial sync',
  },
  {
    id: 6,
    title: 'Insurance names slide after reserve rule tightening discussion',
    source: 'Capital Journal BD',
    timestamp: '2026-04-21 11:43',
    asset: 'Insurance Sector',
    category: 'Regulatory Update',
    sentiment: 'Negative',
    relevanceScore: 84,
    tradeScore: 83,
    tradeBias: 'Short Bias',
    actionTag: 'Tradeable',
    impact: 'High',
    status: 'Ranked',
    syncState: 'Synced',
  },
]

export const apiStatusItems = [
  {
    name: 'Primary News Feed API',
    state: 'Online',
    status: 'Healthy',
    responseTime: '210ms',
    syncState: 'Running',
    lastChecked: '14:42',
  },
  {
    name: 'DSE Market Data API',
    state: 'Online',
    status: 'Healthy',
    responseTime: '184ms',
    syncState: 'Running',
    lastChecked: '14:42',
  },
  {
    name: 'Sentiment Scoring Worker',
    state: 'Online',
    status: 'Healthy',
    responseTime: '96ms',
    syncState: 'Idle',
    lastChecked: '14:41',
  },
  {
    name: 'Ranking Aggregator',
    state: 'Degraded',
    status: 'Delayed',
    responseTime: '912ms',
    syncState: 'Retrying',
    lastChecked: '14:40',
  },
]

export const apiMonitoringSummary = [
  {
    label: 'Connected APIs',
    value: '7',
    change: '6 healthy, 1 delayed',
    tone: 'info',
  },
  {
    label: 'Avg Response Time',
    value: '286ms',
    change: 'Within alert threshold',
    tone: 'success',
  },
  {
    label: 'Failed Sync Attempts',
    value: '3',
    change: 'Last 24 hours',
    tone: 'warning',
  },
  {
    label: 'Current Ingestion',
    value: 'Running',
    change: '2 providers actively polling',
    tone: 'success',
  },
]

export const apiProviders = [
  {
    name: 'Bangladesh Bank Feed',
    endpoint: '/feeds/bb/circulars',
    health: 'Healthy',
    responseTime: '182ms',
    lastSync: '14:42:08',
    successCount: 128,
    failureCount: 1,
    ingestionState: 'Running',
    ingestionTone: 'success',
  },
  {
    name: 'DSE Disclosures API',
    endpoint: '/feeds/dse/disclosures',
    health: 'Healthy',
    responseTime: '221ms',
    lastSync: '14:41:54',
    successCount: 204,
    failureCount: 2,
    ingestionState: 'Running',
    ingestionTone: 'success',
  },
  {
    name: 'Macro News Provider',
    endpoint: '/feeds/macro/news',
    health: 'Delayed',
    responseTime: '944ms',
    lastSync: '14:39:16',
    successCount: 96,
    failureCount: 8,
    ingestionState: 'Retrying',
    ingestionTone: 'warning',
  },
  {
    name: 'Sector Intelligence API',
    endpoint: '/feeds/sectors/intelligence',
    health: 'Failed',
    responseTime: 'Timeout',
    lastSync: '14:21:03',
    successCount: 77,
    failureCount: 14,
    ingestionState: 'Stopped',
    ingestionTone: 'danger',
  },
]

export const rankingFormula = {
  title: 'Trade confidence model',
  description:
    'Each incoming news item receives a trade-focused confidence score based on freshness, source trust, asset relevance, sentiment strength, and expected move potential.',
  expression:
    'Trade Score = (Recency × 0.15) + (Credibility × 0.20) + (Asset Relevance × 0.25) + (Sentiment Strength × 0.20) + (Move Potential × 0.20)',
}

export const rankingBreakdownItems = [
  {
    id: 1,
    position: 1,
    title: 'DSE-listed textile exporters gain on fresh EU order recovery reports',
    recencyScore: 90,
    sourceCredibilityScore: 82,
    marketRelevanceScore: 92,
    sentimentWeight: 84,
    volatilityImpactScore: 88,
    finalRankingScore: 86,
    sentimentLabel: 'Long setup likely',
    reason: 'Fresh sector-positive export news with strong asset relevance and high probability of a bullish trade setup.',
  },
  {
    id: 2,
    position: 2,
    title: 'Bangladesh Bank adjusts liquidity support guidance for commercial banks',
    recencyScore: 94,
    sourceCredibilityScore: 96,
    marketRelevanceScore: 83,
    sentimentWeight: 62,
    volatilityImpactScore: 79,
    finalRankingScore: 72,
    sentimentLabel: 'Watchlist only',
    reason: 'Official central bank source makes it important, but neutral sentiment lowers direct tradeability.',
  },
  {
    id: 3,
    position: 3,
    title: 'Insurance names slide after reserve rule tightening discussion',
    recencyScore: 72,
    sourceCredibilityScore: 78,
    marketRelevanceScore: 85,
    sentimentWeight: 88,
    volatilityImpactScore: 83,
    finalRankingScore: 83,
    sentimentLabel: 'Short setup likely',
    reason: 'Sharp negative sentiment and sector relevance make this more actionable for a bearish trade setup.',
  },
  {
    id: 4,
    position: 4,
    title: 'Pharma sector sentiment rises after new export incentive discussion',
    recencyScore: 75,
    sourceCredibilityScore: 74,
    marketRelevanceScore: 80,
    sentimentWeight: 81,
    volatilityImpactScore: 74,
    finalRankingScore: 78,
    sentimentLabel: 'Tradeable long bias',
    reason: 'Supportive catalyst with balanced trade inputs, though conviction is below the top setup.',
  },
]

export const rankingLogicItems = [
  {
    title: 'Sentiment Strength',
    description: 'Strong directional sentiment increases bullish or bearish trade confidence.',
    meta: 'Weight: 20%',
  },
  {
    title: 'Source Credibility',
    description: 'Official circulars, exchange disclosures, and trusted desks get higher trade confidence.',
    meta: 'Weight: 20%',
  },
  {
    title: 'Asset Relevance',
    description: 'Measures how directly the news can affect the target asset or sector for a trade setup.',
    meta: 'Weight: 25%',
  },
  {
    title: 'Recency Signal',
    description: 'Fresh news gets higher trading value before the move is priced in.',
    meta: 'Weight: 15%',
  },
  {
    title: 'Move Potential',
    description: 'Estimates whether the news can create a tradeable short-term move worth acting on.',
    meta: 'Weight: 20%',
  },
]

export const systemStatusSummary = [
  {
    label: 'Active Alerts',
    value: '3',
    change: '1 critical, 2 warnings',
    tone: 'warning',
  },
  {
    label: 'Error Count',
    value: '17',
    change: 'Last 24 hours',
    tone: 'warning',
  },
  {
    label: 'Warning Count',
    value: '28',
    change: 'Scheduler and API latency',
    tone: 'info',
  },
  {
    label: 'Last Full Cycle',
    value: '14:41:22',
    change: 'Completed successfully',
    tone: 'success',
  },
]

export const systemServices = [
  {
    name: 'Ingestion Engine',
    type: 'Pipeline Service',
    status: 'Running',
    lastSuccessfulRun: '14:41:22',
    errorCount: 2,
    warningCount: 4,
    summary: 'Polling providers normally with one delayed upstream source.',
  },
  {
    name: 'Ranking Engine',
    type: 'Scoring Service',
    status: 'Running',
    lastSuccessfulRun: '14:40:58',
    errorCount: 1,
    warningCount: 3,
    summary: 'Scoring active, queue slightly elevated but stable.',
  },
  {
    name: 'Signal Engine',
    type: 'Decision Service',
    status: 'Idle',
    lastSuccessfulRun: '14:36:10',
    errorCount: 0,
    warningCount: 1,
    summary: 'Awaiting new ranked items above signal threshold.',
  },
  {
    name: 'Database',
    type: 'Storage Layer',
    status: 'Running',
    lastSuccessfulRun: '14:42:01',
    errorCount: 0,
    warningCount: 0,
    summary: 'Connections healthy, writes and reads within baseline latency.',
  },
  {
    name: 'Scheduler Jobs',
    type: 'Job Orchestrator',
    status: 'Delayed',
    lastSuccessfulRun: '14:35:42',
    errorCount: 4,
    warningCount: 11,
    summary: 'Two jobs retried after provider timeout and queue congestion.',
  },
  {
    name: 'Notifications',
    type: 'Alert Dispatcher',
    status: 'Paused',
    lastSuccessfulRun: '14:18:21',
    errorCount: 10,
    warningCount: 9,
    summary: 'Paused after repeated downstream webhook delivery failures.',
  },
]

export const activeAlerts = [
  {
    id: 1,
    title: 'Sector Intelligence API timeout',
    message: 'Provider has failed 3 consecutive sync cycles and ingestion is currently stopped.',
    level: 'Critical',
    tone: 'danger',
    time: '15:02',
  },
  {
    id: 2,
    title: 'Scheduler backlog rising',
    message: 'Job queue depth crossed the warning threshold and retry delay is increasing.',
    level: 'Warning',
    tone: 'warning',
    time: '14:57',
  },
  {
    id: 3,
    title: 'Notification delivery paused',
    message: 'Webhook notifications paused until failure rate drops below the configured limit.',
    level: 'Warning',
    tone: 'warning',
    time: '14:49',
  },
]

export const logSummaryItems = [
  {
    id: 1,
    source: 'Ingestion Engine',
    message: 'Completed cycle for 4 providers, 2 items queued for reprocessing.',
    time: '14:41:22',
  },
  {
    id: 2,
    source: 'Ranking Engine',
    message: 'Assigned new final scores to 18 items, 3 crossed alert threshold.',
    time: '14:40:58',
  },
  {
    id: 3,
    source: 'Scheduler Jobs',
    message: 'Retry scheduled for macro provider after delayed sync completion.',
    time: '14:39:40',
  },
  {
    id: 4,
    source: 'Notifications',
    message: 'Webhook dispatcher paused by circuit breaker after repeated failures.',
    time: '14:18:21',
  },
]

export const analyticsSummary = [
  {
    label: 'Total News Today',
    value: '248',
    change: '+8.3% vs yesterday',
    tone: 'info',
  },
  {
    label: 'High Priority News',
    value: '39',
    change: '16% of all items',
    tone: 'warning',
  },
  {
    label: 'Processing Success Rate',
    value: '96.8%',
    change: 'Above target threshold',
    tone: 'success',
  },
  {
    label: 'Average Trade Score',
    value: '74%',
    change: 'Moderate-to-strong tradeability',
    tone: 'success',
  },
]

export const sourceWiseCounts = [
  { label: 'Bangladesh Bank Circular', value: 64, percent: 100 },
  { label: 'Market News BD', value: 52, percent: 81 },
  { label: 'Economic Daily', value: 46, percent: 72 },
  { label: 'Policy Monitor', value: 38, percent: 59 },
  { label: 'Capital Journal BD', value: 31, percent: 48 },
]

export const sentimentDistribution = [
  { label: 'Positive', value: 44, color: '#22c55e' },
  { label: 'Neutral', value: 38, color: '#94a3b8' },
  { label: 'Negative', value: 18, color: '#f87171' },
]

export const topImpactedAssets = [
  { label: 'Banking Basket', value: 28, percent: 100 },
  { label: 'Textile Exporters', value: 24, percent: 86 },
  { label: 'Pharma Index', value: 19, percent: 68 },
  { label: 'Insurance Sector', value: 16, percent: 57 },
  { label: 'Cement & Materials', value: 14, percent: 50 },
]

export const rankingDistribution = [
  { label: '80%+ Tradeable', value: 11, percent: 42 },
  { label: '70-79% Watchlist', value: 24, percent: 100 },
  { label: '60-69% Caution', value: 31, percent: 81 },
  { label: '50-59% Low Conviction', value: 18, percent: 39 },
  { label: 'Below 50% Avoid', value: 7, percent: 15 },
]

export const systemHealthItems = [
  { label: 'Sync Status', value: 'Running' },
  { label: 'Last Successful Sync', value: '14:41:22' },
  { label: 'Queue Depth', value: '12 jobs' },
  { label: 'Failed Jobs', value: '1 retrying' },
  { label: 'Cache State', value: 'Warm' },
  { label: 'Database Status', value: 'Connected' },
]

export const chartSummary = {
  statsOverview: [42, 68, 51, 83, 74, 92],
  signalTrend: [28, 34, 49, 45, 61, 72],
  analyticsVolume: [58, 63, 71, 66, 82, 94],
  analyticsSuccess: [88, 90, 93, 95, 96, 97],
}
