import { appConfig } from './config'

export async function getDashboardDataFromApi() {
  const response = await fetch(`${appConfig.apiBaseUrl}/api/dashboard`)

  if (!response.ok) {
    throw new Error(`Dashboard request failed with status ${response.status}`)
  }

  return response.json()
}

export async function getDashboardNewsFromApi(params = {}) {
  const searchParams = new URLSearchParams()

  Object.entries(params).forEach(([key, value]) => {
    if (value === undefined || value === null || value === '' || value === 'all') {
      return
    }

    searchParams.set(key, String(value))
  })

  const queryString = searchParams.toString()
  const url = `${appConfig.apiBaseUrl}/api/dashboard/news${queryString ? `?${queryString}` : ''}`
  const response = await fetch(url)

  if (!response.ok) {
    throw new Error(`Dashboard news request failed with status ${response.status}`)
  }

  return response.json()
}

export async function getSocialSentimentFromApi({ source = 'truthsocial', timeframe = '1d' } = {}) {
  const searchParams = new URLSearchParams({
    source,
    timeframe,
  })

  const response = await fetch(`${appConfig.apiBaseUrl}/api/dashboard/social-sentiment?${searchParams.toString()}`)

  if (!response.ok) {
    throw new Error(`Social sentiment request failed with status ${response.status}`)
  }

  return response.json()
}


export async function getEarningsFromApi() {
  const response = await fetch(`${appConfig.apiBaseUrl}/api/dashboard/earnings`)

  if (!response.ok) {
    throw new Error(`Earnings request failed with status ${response.status}`)
  }

  return response.json()
}

export async function getEconomicCalendarFromApi() {
  const response = await fetch(`${appConfig.apiBaseUrl}/api/economic-calendar`)

  if (!response.ok) {
    throw new Error(`Economic calendar request failed with status ${response.status}`)
  }

  return response.json()
}
