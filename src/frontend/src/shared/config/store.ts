
import { create } from 'zustand'

type Theme = 'light' | 'dark'
type Language = 'ru' | 'en'

interface AppSettings {
  theme: Theme
  language: Language

  setTheme: (theme: Theme) => void
  toggleTheme: () => void

  setLanguage: (language: Language) => void
  toggleLanguage: () => void
}

// Применяем тему ко всему приложению
const applyTheme = (theme: Theme) => {
  document.documentElement.classList.toggle(
    'dark',
    theme === 'dark'
  )
}

// Начальная тема
applyTheme('dark')

export const useAppStore = create<AppSettings>((set) => ({
  theme: 'dark',
  language: 'ru',

  setTheme: (theme) => {
    applyTheme(theme)
    set({ theme })
  },

  toggleTheme: () =>
    set((state) => {
      const newTheme = state.theme === 'dark' ? 'light' : 'dark'

      applyTheme(newTheme)

      return { theme: newTheme }
    }),

  setLanguage: (language) => set({ language }),

  toggleLanguage: () =>
    set((state) => ({
      language: state.language === 'ru' ? 'en' : 'ru',
    })),
}))
