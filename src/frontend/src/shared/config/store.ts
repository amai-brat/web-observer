
import { create } from 'zustand'
import { persist } from 'zustand/middleware'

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

const getInitialLanguage = (): Language => {
  if (typeof navigator === 'undefined') return 'ru'

  return navigator.language.toLowerCase().startsWith('ru')
    ? 'ru'
    : 'en'
}

const getInitialTheme = (): Theme => {
  const savedTheme = localStorage.getItem('theme')

  return savedTheme === 'light' || savedTheme === 'dark'
    ? savedTheme
    : 'dark'
}

const applyTheme = (theme: Theme) => {
  document.documentElement.classList.toggle('dark', theme === 'dark')
}

export const useAppStore = create<AppSettings>()(
  persist(
    (set) => ({
      theme: getInitialTheme(),
      language: getInitialLanguage(),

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
    }),
    {
      name: 'webobserver-settings',
      partialize: (state) => ({
        theme: state.theme,
        language: state.language,
      }),
    },
  ),
)
