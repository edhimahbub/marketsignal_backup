export const appConfig = {
  apiBaseUrl: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000',
  dataProvider: import.meta.env.VITE_DATA_PROVIDER || 'mock',
}
