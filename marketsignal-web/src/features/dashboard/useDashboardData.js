import { useCallback, useEffect, useRef, useState } from 'react'
import { getDashboardData, getDashboardNews, getEarningsData, getEconomicCalendar, getSocialSentiment } from '../../services/dashboardDataService'

const DEFAULT_REFRESH_INTERVAL_MS = 30000

export function useDashboardData() {
  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [refreshing, setRefreshing] = useState(false)
  const [error, setError] = useState(null)
  const [lastUpdated, setLastUpdated] = useState(null)
  const intervalRef = useRef(null)

  const load = useCallback(async ({ silent = false } = {}) => {
    try {
      if (silent) {
        setRefreshing(true)
      } else {
        setLoading(true)
      }

      setError(null)
      const result = await getDashboardData()
      setData(result)
      setLastUpdated(new Date())
      return result
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error occurred')
      return null
    } finally {
      setLoading(false)
      setRefreshing(false)
    }
  }, [])

  useEffect(() => {
    let active = true

    async function initialize() {
      const result = await load()
      if (!active) {
        return
      }

      const refreshIntervalSeconds = result?.refreshMeta?.refreshIntervalSeconds ?? DEFAULT_REFRESH_INTERVAL_MS / 1000
      const refreshIntervalMs = Math.max(refreshIntervalSeconds, 10) * 1000

      intervalRef.current = window.setInterval(() => {
        load({ silent: true })
      }, refreshIntervalMs)
    }

    initialize()

    return () => {
      active = false
      if (intervalRef.current) {
        window.clearInterval(intervalRef.current)
      }
    }
  }, [load])

  return {
    data,
    loading,
    refreshing,
    error,
    lastUpdated,
    refresh: () => load({ silent: true }),
  }
}

export function useDashboardNews(query) {
  const [news, setNews] = useState({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  const loadNews = useCallback(async () => {
    try {
      setLoading(true)
      setError(null)
      const result = await getDashboardNews(query)
      setNews(result)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error occurred')
    } finally {
      setLoading(false)
    }
  }, [query])

  useEffect(() => {
    let active = true

    async function initializeNews() {
      try {
        setLoading(true)
        setError(null)
        const result = await getDashboardNews(query)
        if (active) {
          setNews(result)
        }
      } catch (err) {
        if (active) {
          setError(err instanceof Error ? err.message : 'Unknown error occurred')
        }
      } finally {
        if (active) {
          setLoading(false)
        }
      }
    }

    initializeNews()

    return () => {
      active = false
    }
  }, [query])

  return {
    ...news,
    loading,
    error,
    refresh: loadNews,
  }
}

export function useSocialSentiment(query) {
  const [data, setData] = useState({ source: 'truthsocial', timeframe: '1d', items: [] })
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  const load = useCallback(async () => {
    try {
      setLoading(true)
      setError(null)
      const result = await getSocialSentiment(query)
      setData(result)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error occurred')
    } finally {
      setLoading(false)
    }
  }, [query])

  useEffect(() => {
    let active = true

    async function initialize() {
      try {
        setLoading(true)
        setError(null)
        const result = await getSocialSentiment(query)
        if (active) {
          setData(result)
        }
      } catch (err) {
        if (active) {
          setError(err instanceof Error ? err.message : 'Unknown error occurred')
        }
      } finally {
        if (active) {
          setLoading(false)
        }
      }
    }

    initialize()

    return () => {
      active = false
    }
  }, [query])

  return {
    ...data,
    loading,
    error,
    refresh: load,
  }
}

export function useEarningsData() {
  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  const load = useCallback(async () => {
    try {
      setLoading(true)
      setError(null)
      const result = await getEarningsData()
      setData(result)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error occurred')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true

    async function initialize() {
      try {
        setLoading(true)
        setError(null)
        const result = await getEarningsData()
        if (active) {
          setData(result)
        }
      } catch (err) {
        if (active) {
          setError(err instanceof Error ? err.message : 'Unknown error occurred')
        }
      } finally {
        if (active) {
          setLoading(false)
        }
      }
    }

    initialize()

    return () => {
      active = false
    }
  }, [])

  return {
    data,
    loading,
    error,
    refresh: load,
  }
}

export function useEconomicCalendar() {
  const [items, setItems] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  const load = useCallback(async () => {
    try {
      setLoading(true)
      setError(null)
      setItems(await getEconomicCalendar())
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error occurred')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    let active = true

    async function initialize() {
      try {
        setLoading(true)
        setError(null)
        const result = await getEconomicCalendar()
        if (active) {
          setItems(result)
        }
      } catch (err) {
        if (active) {
          setError(err instanceof Error ? err.message : 'Unknown error occurred')
        }
      } finally {
        if (active) {
          setLoading(false)
        }
      }
    }

    initialize()

    return () => {
      active = false
    }
  }, [])

  return {
    items,
    loading,
    error,
    refresh: load,
  }
}
