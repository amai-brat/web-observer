
import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { toast } from 'react-toastify'
import { useTranslation } from 'react-i18next'
import axios from 'axios'

import { useSignin } from '../../features/auth/model/hooks'

export default function SigninPage() {
  const navigate = useNavigate()
  const signin = useSignin()
  const { t, i18n } = useTranslation()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    try {
      await signin.mutateAsync({
        email: email.trim(),
        password,
      })

      toast.success(t('auth.signinSuccess'))
      navigate('/home', { replace: true })
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 401) {
          toast.error(
            i18n.language === 'ru'
              ? 'Неверный email или пароль'
              : 'Incorrect email or password',
          )
          return
        }

        if (!error.response) {
          toast.error(
            i18n.language === 'ru'
              ? 'Сервер недоступен. Попробуйте позже'
              : 'Server is unavailable. Please try again later',
          )
          return
        }
      }

      toast.error(t('auth.signinError'))
    }
  }

  return (
    <main className="flex min-h-[calc(100vh-64px)] items-center justify-center px-4 py-10">
      <div className="w-full max-w-md rounded-xl border border-gray-200 bg-white p-8 dark:border-gray-800 dark:bg-gray-900">
        <div className="mb-8 text-center">
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white">
            {t('auth.signinTitle')}
          </h1>

          <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">
            {t('auth.signinSubtitle')}
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          <div>
            <label
              htmlFor="email"
              className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
            >
              {t('auth.email')}
            </label>

            <input
              id="email"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              placeholder="example@mail.com"
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            />
          </div>

          <div>
            <label
              htmlFor="password"
              className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
            >
              {t('auth.password')}
            </label>

            <input
              id="password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              placeholder={t('auth.passwordPlaceholder')}
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            />
          </div>

          <button
            type="submit"
            disabled={signin.isPending}
            className="w-full rounded-lg bg-blue-600 px-4 py-3 font-medium text-white transition-colors hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {signin.isPending
              ? t('auth.signingIn')
              : t('auth.signinButton')}
          </button>
        </form>

        <p className="mt-6 text-center text-sm text-gray-600 dark:text-gray-400">
          {t('auth.noAccount')}{' '}
          <Link
            to="/signup"
            className="font-medium text-blue-600 hover:text-blue-700 dark:text-blue-400"
          >
            {t('auth.signupLink')}
          </Link>
        </p>
      </div>
    </main>
  )
}
