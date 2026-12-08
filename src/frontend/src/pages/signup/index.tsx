
import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { toast } from 'react-toastify'
import { useTranslation } from 'react-i18next'
import axios from 'axios'

import { useSignup, useSignin } from '../../features/auth/model/hooks'

export default function SignupPage() {
  const navigate = useNavigate()
  const signup = useSignup()
  const signin = useSignin()
  const { t, i18n } = useTranslation()

  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    const normalizedEmail = email.trim()

    try {
      await signup.mutateAsync({
        name: name.trim(),
        email: normalizedEmail,
        password,
      })
    } catch (error) {
      if (axios.isAxiosError(error)) {
        if (error.response?.status === 409) {
          toast.error(
            i18n.language === 'ru'
              ? 'Пользователь с такой почтой уже зарегистрирован'
              : 'An account with this email already exists',
          )
          return
        }

        if (error.response?.status === 400) {
          toast.error(
            i18n.language === 'ru'
              ? 'Проверьте правильность введённых данных'
              : 'Please check the entered information',
          )
          return
        }
      }

      toast.error(t('auth.signupError'))
      return
    }

    try {
      await signin.mutateAsync({
        email: normalizedEmail,
        password,
      })

      toast.success(
        i18n.language === 'ru'
          ? 'Регистрация завершена! Вы вошли в аккаунт.'
          : 'Registration completed! You are now signed in.',
      )

      navigate('/home', { replace: true })
    } catch {
      toast.info(
        i18n.language === 'ru'
          ? 'Аккаунт создан. Не удалось выполнить автоматический вход — войдите вручную.'
          : 'Your account was created, but automatic sign-in failed. Please sign in manually.',
      )

      navigate('/signin', { replace: true })
    }
  }

  const isPending = signup.isPending || signin.isPending

  return (
    <main className="flex min-h-[calc(100vh-64px)] items-center justify-center px-4 py-10">
      <div className="w-full max-w-md rounded-xl border border-gray-200 bg-white p-8 dark:border-gray-800 dark:bg-gray-900">
        <div className="mb-8 text-center">
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white">
            {t('auth.signupTitle')}
          </h1>

          <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">
            {t('auth.signupSubtitle')}
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          <div>
            <label
              htmlFor="name"
              className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
            >
              {t('auth.name')}
            </label>

            <input
              id="name"
              type="text"
              autoComplete="name"
              required
              value={name}
              onChange={(event) => setName(event.target.value)}
              placeholder={t('auth.namePlaceholder')}
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            />
          </div>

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
              autoComplete="new-password"
              required
              minLength={8}
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              placeholder={t('auth.passwordPlaceholder')}
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            />
          </div>

          <button
            type="submit"
            disabled={isPending}
            className="w-full rounded-lg bg-blue-600 px-4 py-3 font-medium text-white transition-colors hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {isPending
              ? t('auth.signingUp')
              : t('auth.signupButton')}
          </button>
        </form>

        <p className="mt-6 text-center text-sm text-gray-600 dark:text-gray-400">
          {t('auth.haveAccount')}{' '}
          <Link
            to="/signin"
            className="font-medium text-blue-600 hover:text-blue-700 dark:text-blue-400"
          >
            {t('auth.signinLink')}
          </Link>
        </p>
      </div>
    </main>
  )
}
