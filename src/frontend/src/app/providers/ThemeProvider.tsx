
import { useEffect } from 'react'
import { useAppStore } from '../../shared/config/store'

interface ThemeProviderProps {
  children: React.ReactNode
}

export default function ThemeProvider({
  children,
}: ThemeProviderProps) {
  const theme = useAppStore((state) => state.theme)

  useEffect(() => {
    document.documentElement.classList.toggle(
      'dark',
      theme === 'dark',
    )

    localStorage.setItem('theme', theme)
  }, [theme])

  return <>{children}</>
}
