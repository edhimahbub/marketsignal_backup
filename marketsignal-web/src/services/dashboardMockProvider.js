import {
  activeAlerts,
  analyticsSummary,
  apiMonitoringSummary,
  apiProviders,
  apiStatusItems,
  chartSummary,
  logSummaryItems,
  newsFeedItems,
  rankingBreakdownItems,
  rankingDistribution,
  rankingFormula,
  rankingLogicItems,
  sentimentDistribution,
  sourceWiseCounts,
  summaryStats,
  systemHealthItems,
  systemServices,
  systemStatusSummary,
  topImpactedAssets,
} from '../features/dashboard/mockData'

export async function getDashboardDataFromMock() {
  await new Promise((resolve) => setTimeout(resolve, 250))

  return {
    summaryStats,
    newsFeedItems,
    apiStatusItems,
    apiMonitoringSummary,
    apiProviders,
    rankingFormula,
    rankingBreakdownItems,
    rankingLogicItems,
    systemStatusSummary,
    systemServices,
    activeAlerts,
    logSummaryItems,
    analyticsSummary,
    sourceWiseCounts,
    sentimentDistribution,
    topImpactedAssets,
    rankingDistribution,
    systemHealthItems,
    chartSummary,
  }
}
