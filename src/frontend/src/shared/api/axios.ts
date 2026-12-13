
import axios from 'axios'
import { useAuthStore } from '../../features/auth/model/store'

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5170',
  headers: {
    'Content-Type': 'application/json',
  },
})

// Автоматически добавляем JWT к каждому запросу
api.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken

  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

// Обрабатываем истечение или недействительность авторизации
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      useAuthStore.getState().clearAuth()
    }

    return Promise.reject(error)
  },
)
