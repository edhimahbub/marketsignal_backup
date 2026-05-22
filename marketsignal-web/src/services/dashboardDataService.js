import { appConfig } from './config'
import { dashboardContract } from './contracts'
import { getDashboardDataFromApi, getDashboardNewsFromApi, getEarningsFromApi, getEconomicCalendarFromApi, getSocialSentimentFromApi } from './dashboardApiProvider'
import { getDashboardDataFromMock } from './dashboardMockProvider'

export async function getDashboardData() {
  const provider = appConfig.dataProvider
  const data = provider === 'api'
    ? await getDashboardDataFromApi()
    : await getDashboardDataFromMock()

  return {
    ...dashboardContract,
    ...data,
  }
}

export async function getDashboardNews(params = {}) {
  const provider = appConfig.dataProvider

  if (provider !== 'api') {
    const data = await getDashboardDataFromMock()
    const items = data.newsFeedItems ?? []
    return {
      items,
      page: 1,
      pageSize: items.length,
      totalCount: items.length,
      totalPages: items.length > 0 ? 1 : 0,
    }
  }

  const newsResult = await getDashboardNewsFromApi(params)

  return {
    items: (newsResult.items ?? []).map((item) => {
      const publishedAt = item.publishedAt ? new Date(item.publishedAt) : null
      const analyzedAtRaw = item.analyzedAt || item.updatedAt || item.publishedAt
      const analyzedAt = analyzedAtRaw ? new Date(analyzedAtRaw) : null
      const expiresAt = publishedAt ? new Date(publishedAt.getTime() + 5 * 60 * 1000) : null
      const isExpired = typeof item.isExpired === 'boolean'
        ? item.isExpired
        : (expiresAt ? Date.now() > expiresAt.getTime() : false)

      return {
        id: item.id,
        title: item.title,
        source: item.sourceName,
        publishedAt: publishedAt ? publishedAt.toLocaleString('sv-SE').replace('T', ' ') : '-',
        analyzedAt: analyzedAt ? analyzedAt.toLocaleString('sv-SE').replace('T', ' ') : '-',
        expiresAt: expiresAt ? expiresAt.toLocaleString('sv-SE').replace('T', ' ') : '-',
        isExpired,
        ttlLabel: isExpired ? 'Expired' : 'Active for 5 min',
        asset: item.assetName || item.sourceName,
        category: item.category || item.sourceType || 'News Feed',
        sentiment: item.sentiment || 'Neutral',
        relevanceScore: item.impactScore,
        tradeScore: item.rankingScore,
        tradeBias: (item.sentiment || '').toLowerCase() === 'positive'
          ? 'Long Bias'
          : (item.sentiment || '').toLowerCase() === 'negative'
            ? 'Short Bias'
            : 'Neutral',
        actionTag: item.rankingScore >= 80 ? 'Tradeable' : item.rankingScore >= 60 ? 'Watchlist' : 'Caution',
        impact: item.impactScore >= 80 ? 'High' : item.impactScore >= 50 ? 'Medium' : 'Low',
        status: isExpired ? 'Expired' : item.rankingScore >= 75 ? 'Ranked' : 'Processed',
        syncState: item.ingestionStatus || 'Synced',
        summary: item.summary,
        url: item.sourceUrl,
      }
    }),
    page: newsResult.page,
    pageSize: newsResult.pageSize,
    totalCount: newsResult.totalCount,
    totalPages: newsResult.totalPages,
  }
}

export async function getSocialSentiment(params = {}) {
  const provider = appConfig.dataProvider

  if (provider !== 'api') {
    return {
      source: params.source || 'truthsocial',
      timeframe: params.timeframe || '1d',
      items: [],
    }
  }

  return getSocialSentimentFromApi(params)
}


function normalizeEarningsItem(item) {
  const reportDate = item.reportDate ? new Date(item.reportDate) : null
  const epsActual = item.epsActual ?? null
  const epsEstimate = item.epsEstimate ?? null
  const revenueActual = item.revenueActual ?? null
  const revenueEstimate = item.revenueEstimate ?? null
  const statusText = String(item.status || '').toLowerCase()
  const isReported = Boolean(
    epsActual !== null ||
    revenueActual !== null ||
    statusText === 'reported'
  )

  let resultLabel = item.resultLabel || 'Upcoming'

  if (isReported) {
    const hasEps = epsActual !== null && epsEstimate !== null
    const hasRevenue = revenueActual !== null && revenueEstimate !== null
    const epsBeat = hasEps && Number(epsActual) >= Number(epsEstimate)
    const revenueBeat = hasRevenue && Number(revenueActual) >= Number(revenueEstimate)

    if ((hasEps || hasRevenue) && (!hasEps || epsBeat) && (!hasRevenue || revenueBeat)) {
      resultLabel = 'Beat'
    } else if ((hasEps || hasRevenue) && (!hasEps || !epsBeat) && (!hasRevenue || !revenueBeat)) {
      resultLabel = 'Miss'
    } else {
      resultLabel = 'Mixed'
    }
  }

  const marketBias = item.marketBias || (
    resultLabel === 'Beat'
      ? 'Bullish'
      : resultLabel === 'Miss'
        ? 'Bearish'
        : resultLabel === 'Mixed'
          ? 'Neutral'
          : 'Watch'
  )

  return {
    id: item.id ?? `${item.symbol}-${item.reportDate}`,
    symbol: item.symbol || '-',
    companyName: item.companyName || item.symbol || '-',
    reportDate: reportDate ? reportDate.toLocaleDateString('en-CA') : '-',
    timeOfDay: item.timeOfDay || 'Unknown',
    fiscalPeriod: item.fiscalPeriod || '-',
    fiscalYear: item.fiscalYear || '-',
    epsEstimate,
    epsActual,
    revenueEstimate,
    revenueActual,
    surprisePercent: item.surprisePercent ?? null,
    status: item.status || (isReported ? 'Reported' : 'Upcoming'),
    sourceName: item.sourceName || 'FMP/Finnhub',
    resultLabel,
    marketBias,
    importanceScore: item.importanceScore ?? item.rankingScore ?? 50,
    updatedAt: item.updatedAt || item.createdAt || null,
  }
}

export async function getEarningsData() {
  const provider = appConfig.dataProvider

  if (provider !== 'api') {
    const items = [
      {
        id: 'mock-nvda',
        symbol: 'NVDA',
        companyName: 'NVIDIA Corporation',
        reportDate: '2026-05-22',
        timeOfDay: 'After Market',
        epsEstimate: 5.58,
        epsActual: null,
        revenueEstimate: 24500000000,
        revenueActual: null,
        surprisePercent: null,
        status: 'Upcoming',
        sourceName: 'FMP + Finnhub',
        importanceScore: 92,
      },
      {
        id: 'mock-aapl',
        symbol: 'AAPL',
        companyName: 'Apple Inc.',
        reportDate: '2026-05-18',
        timeOfDay: 'After Market',
        epsEstimate: 1.51,
        epsActual: 1.63,
        revenueEstimate: 90500000000,
        revenueActual: 91800000000,
        surprisePercent: 7.95,
        status: 'Reported',
        sourceName: 'FMP',
        importanceScore: 88,
      },
    ].map(normalizeEarningsItem)

    return {
      summary: {
        todayCount: items.filter((item) => item.reportDate === new Date().toLocaleDateString('en-CA')).length,
        upcomingCount: items.filter((item) => item.status === 'Upcoming').length,
        reportedCount: items.filter((item) => item.status === 'Reported').length,
        highImpactCount: items.filter((item) => item.importanceScore >= 80).length,
      },
      upcoming: items.filter((item) => item.status === 'Upcoming'),
      reported: items.filter((item) => item.status === 'Reported'),
      topSurprises: items.filter((item) => item.status === 'Reported'),
    }
  }
  const result = await getEarningsFromApi()
  const rawItems = Array.isArray(result)
    ? result
    : (result.items ?? result.events ?? [])

  const items = rawItems.map(normalizeEarningsItem)

  const upcoming = (result.upcoming ?? items.filter((item) => item.status === 'Upcoming'))
    .map(normalizeEarningsItem)

  const reported = (result.reported ?? items.filter((item) => item.status === 'Reported'))
    .map(normalizeEarningsItem)

  const topSurprises = (result.topSurprises ?? reported)
    .map(normalizeEarningsItem)
    .sort((a, b) => Math.abs(Number(b.surprisePercent || 0)) - Math.abs(Number(a.surprisePercent || 0)))
    .slice(0, 5)

  return {
    summary: {
      todayCount: result.summary?.todayCount ?? items.filter((item) => item.reportDate === new Date().toLocaleDateString('en-CA')).length,
      upcomingCount: result.summary?.upcomingCount ?? upcoming.length,
      reportedCount: result.summary?.reportedCount ?? reported.length,
      highImpactCount: result.summary?.highImpactCount ?? items.filter((item) => item.importanceScore >= 80).length,
    },
    upcoming,
    reported,
    topSurprises,
  }
}

function normalizeEconomicEvent(item) {
  const observationDate = item.observationDate ? new Date(item.observationDate) : null
  const releasedAt = item.releasedAt ? new Date(item.releasedAt) : null
  const lastCheckedAt = item.lastCheckedAt ? new Date(item.lastCheckedAt) : null

  return {
    id: item.id,
    seriesId: item.seriesId,
    eventName: item.eventName,
    category: item.category,
    country: item.country,
    latestValue: item.latestValue,
    previousValue: item.previousValue,
    changeValue: item.changeValue,
    units: item.units,
    impactLevel: item.impactLevel || 'Medium',
    marketBias: item.marketBias || 'Neutral',
    observationDate,
    releasedAt,
    lastCheckedAt,
    observationDateLabel: observationDate ? observationDate.toLocaleDateString('en-CA') : '-',
    releasedAtLabel: releasedAt ? releasedAt.toLocaleString('sv-SE').replace('T', ' ') : '-',
    lastCheckedAtLabel: lastCheckedAt ? lastCheckedAt.toLocaleString('sv-SE').replace('T', ' ') : '-',
  }
}

export async function getEconomicCalendar() {
  if (appConfig.dataProvider !== 'api') {
    return []
  }

  const items = await getEconomicCalendarFromApi()
  return (items ?? []).map(normalizeEconomicEvent)
}
