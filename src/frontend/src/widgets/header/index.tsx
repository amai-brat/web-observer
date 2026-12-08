
import { Link, NavLink, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { toast } from 'react-toastify'

import { useAppStore } from '../../shared/config/store'
import { useAuthStore } from '../../features/auth/model/store'

export default function Header() {
  const navigate = useNavigate()
  const { t, i18n } = useTranslation()

  const theme = useAppStore((state) => state.theme)
  const language = useAppStore((state) => state.language)
  const setLanguage = useAppStore((state) => state.setLanguage)
  const toggleTheme = useAppStore((state) => state.toggleTheme)

  const accessToken = useAuthStore((state) => state.accessToken)
  const setAccessToken = useAuthStore((state) => state.setAccessToken)
  const clearAuth = useAuthStore((state) => state.clearAuth)

  const handleLanguageChange = () => {
    const newLanguage = language === 'ru' ? 'en' : 'ru'

    setLanguage(newLanguage)
    i18n.changeLanguage(newLanguage)
  }

  const handleTestLogin = () => {
    setAccessToken('test-token')
    toast.success(
      language === 'ru'
        ? 'Тестовый вход выполнен!'
        : 'Test login successful!',
    )
    navigate('/home', { replace: true })
  }

  const handleLogout = () => {
    clearAuth()
    toast.success(
      language === 'ru'
        ? 'Вы вышли из аккаунта'
        : 'You have logged out',
    )
    navigate('/', { replace: true })
  }

  return (
    <header className="flex flex-wrap items-center justify-between gap-4 border-b border-gray-200 bg-white px-5 py-4 dark:border-gray-700 dark:bg-gray-950">
      <div className="flex flex-wrap items-center gap-8">
        <Link
          to="/"
          className="text-xl font-bold text-gray-900 dark:text-white"
        >
          WebObserver
        </Link>

        <nav className="flex flex-wrap items-center gap-5">
          <NavLink
            to="/"
            className={({ isActive }) =>
              `text-sm ${
                isActive
                  ? 'font-semibold text-blue-600'
                  : 'text-gray-600 hover:text-blue-600 dark:text-gray-300'
              }`
            }
          >
            {t('header.home')}
          </NavLink>

          {accessToken && (
            <NavLink
              to="/home"
              className={({ isActive }) =>
                `text-sm ${
                  isActive
                    ? 'font-semibold text-blue-600'
                    : 'text-gray-600 hover:text-blue-600 dark:text-gray-300'
                }`
              }
            >
              {t('header.resources')}
            </NavLink>
          )}
        </nav>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <button
          type="button"
          onClick={handleLanguageChange}
          className="rounded-md border border-gray-300 px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 dark:border-gray-600 dark:text-white dark:hover:bg-gray-800"
          aria-label="Change language"
        >
          {language.toUpperCase()}
        </button>

        <button
          type="button"
          onClick={toggleTheme}
          className="rounded-md border border-gray-300 px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 dark:border-gray-600 dark:text-white dark:hover:bg-gray-800"
          aria-label="Change theme"
        >
          {theme === 'dark' ? '☀️' : '🌙'}
        </button>

        {accessToken ? (
          <button
            type="button"
            onClick={handleLogout}
            className="rounded-md bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
          >
            {t('header.logout')}
          </button>
        ) : (
          <>
            <button
              type="button"
              onClick={handleTestLogin}
              className="rounded-md bg-green-600 px-4 py-2 text-sm font-medium text-white hover:bg-green-700"
            >
              {language === 'ru' ? 'Тестовый вход' : 'Test login'}
            </button>

            <Link
              to="/signin"
              className="rounded-md px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 dark:text-white dark:hover:bg-gray-800"
            >
              {t('header.login')}
            </Link>

            <Link
              to="/signup"
              className="rounded-md bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
            >
              {t('header.signup')}
            </Link>
          </>
        )}
      </div>
    </header>
  )
}
