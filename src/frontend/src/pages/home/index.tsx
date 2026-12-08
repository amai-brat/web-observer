
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { toast } from 'react-toastify'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import {
  createTrackedResource,
  deleteTrackedResource,
  getTemplates,
  getTrackedResource,
  getTrackedResources,
} from '../../entities/user/tracked-resource/api'

const schedules = [
  { value: 'day', labelKey: 'schedule.day', cron: '0 0 * * *' },
  { value: 'week', labelKey: 'schedule.week', cron: '0 0 * * 0' },
  { value: 'month', labelKey: 'schedule.month', cron: '0 0 1 * *' },
] as const

type Schedule = (typeof schedules)[number]['value']

function getSchedule(cron: string): Schedule | null {
  return schedules.find((item) => item.cron === cron)?.value ?? null
}

function formatDate(value: string | null, fallback: string) {
  if (!value) return fallback

  return new Date(value).toLocaleString()
}

export default function HomePage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()

  const [isFormOpen, setIsFormOpen] = useState(false)
  const [templateId, setTemplateId] = useState('')
  const [url, setUrl] = useState('')
  const [schedule, setSchedule] = useState<Schedule>('day')
  const [saveToStorage, setSaveToStorage] = useState(false)

  const [search, setSearch] = useState('')
  const [templateFilter, setTemplateFilter] = useState('all')
  const [scheduleFilter, setScheduleFilter] = useState('all')

  const templatesQuery = useQuery({
    queryKey: ['templates'],
    queryFn: getTemplates,
  })

  const resourcesQuery = useQuery({
    queryKey: ['tracked-resources'],
    queryFn: async () => {
      const response = await getTrackedResources()

      const details = await Promise.all(
        response.items.map((item) => getTrackedResource(item.id)),
      )

      return {
        ...response,
        items: details,
      }
    },
  })

  const templates = templatesQuery.data?.templates ?? []
  const resources = resourcesQuery.data?.items ?? []

  const selectedSchedule = schedules.find(
    (item) => item.value === schedule,
  )

  const createMutation = useMutation({
    mutationFn: createTrackedResource,
    onSuccess: async () => {
      await queryClient.invalidateQueries({
        queryKey: ['tracked-resources'],
      })

      toast.success(t('home.addSuccess'))
      setUrl('')
      setTemplateId('')
      setSchedule('day')
      setSaveToStorage(false)
      setIsFormOpen(false)
    },
    onError: () => {
      toast.error('Не удалось создать ресурс')
    },
  })

  const deleteMutation = useMutation({
    mutationFn: deleteTrackedResource,
    onSuccess: async () => {
      await queryClient.invalidateQueries({
        queryKey: ['tracked-resources'],
      })

      toast.success(t('home.deleteSuccess'))
    },
    onError: () => {
      toast.error('Не удалось удалить ресурс')
    },
  })

  const handleAddResource = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    const selectedTemplate = templates.find(
      (item) => String(item.id) === templateId,
    )

    if (!selectedTemplate || !selectedSchedule) return

    if (selectedTemplate.discriminator !== 'file') {
      toast.error('Этот тип шаблона пока не поддерживается')
      return
    }

    createMutation.mutate({
      $type: 'file',
      templateId: selectedTemplate.id,
      cronExpression: selectedSchedule.cron,
      saveToStorage: selectedTemplate.supportsStorage
        ? saveToStorage
        : null,
      fileUrl: url,
    })
  }

  const handleDeleteResource = (id: string) => {
    if (window.confirm(t('home.deleteConfirm'))) {
      deleteMutation.mutate(id)
    }
  }

  const filteredResources = resources.filter((resource) => {
    const searchValue = search.trim().toLowerCase()

    const matchesSearch = resource.fileUrl
      .toLowerCase()
      .includes(searchValue)

    const template = templates.find(
      (item) => item.id === resource.templateId,
    )

    const matchesTemplate =
      templateFilter === 'all' ||
      String(resource.templateId) === templateFilter

    const matchesSchedule =
      scheduleFilter === 'all' ||
      getSchedule(resource.cronExpression) === scheduleFilter

    return (
      matchesSearch &&
      matchesTemplate &&
      matchesSchedule &&
      template !== undefined
    )
  })

  const hasActiveFilters =
    search.trim() !== '' ||
    templateFilter !== 'all' ||
    scheduleFilter !== 'all'

  const resetFilters = () => {
    setSearch('')
    setTemplateFilter('all')
    setScheduleFilter('all')
  }

  const getScheduleLabel = (cron: string) => {
    const item = schedules.find((scheduleItem) => scheduleItem.cron === cron)

    return item ? t(item.labelKey) : cron
  }

  const isLoading = templatesQuery.isLoading || resourcesQuery.isLoading
  const hasError = templatesQuery.isError || resourcesQuery.isError

  return (
    <main className="mx-auto min-h-screen max-w-7xl px-6 py-8">
      <div className="mb-8 flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white">
            {t('home.title')}
          </h1>

          <p className="mt-2 text-gray-500 dark:text-gray-400">
            {t('home.subtitle')}
          </p>
        </div>

        <button
          type="button"
          onClick={() => {
            setTemplateId(String(templates[0]?.id ?? ''))
            setIsFormOpen(true)
          }}
          disabled={templates.length === 0}
          className="rounded-lg bg-blue-600 px-5 py-3 font-medium text-white transition hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
        >
          + {t('home.addResource')}
        </button>
      </div>

      {isFormOpen && (
        <section className="mb-8 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-700 dark:bg-gray-900">
          <div className="mb-6 flex items-center justify-between">
            <h2 className="text-xl font-semibold text-gray-900 dark:text-white">
              {t('home.addResource')}
            </h2>

            <button
              type="button"
              onClick={() => setIsFormOpen(false)}
              aria-label={t('common.close')}
              className="text-2xl text-gray-400 hover:text-gray-700 dark:hover:text-white"
            >
              ×
            </button>
          </div>

          <form onSubmit={handleAddResource} className="space-y-5">
            <div>
              <label
                htmlFor="resource-template"
                className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
              >
                {t('home.template')}
              </label>

              <select
                id="resource-template"
                value={templateId}
                onChange={(event) => setTemplateId(event.target.value)}
                required
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              >
                {templates
                  .filter((item) => item.discriminator === 'file')
                  .map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.name}
                    </option>
                  ))}
              </select>
            </div>

            <div>
              <label
                htmlFor="resource-url"
                className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
              >
                URL
              </label>

              <input
                id="resource-url"
                type="url"
                value={url}
                onChange={(event) => setUrl(event.target.value)}
                placeholder="https://example.com/file.pdf"
                required
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              />
            </div>

            {templates.find((item) => String(item.id) === templateId)
              ?.supportsStorage && (
              <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
                <input
                  type="checkbox"
                  checked={saveToStorage}
                  onChange={(event) => setSaveToStorage(event.target.checked)}
                  className="h-4 w-4"
                />
                Сохранять снапшоты в хранилище
              </label>
            )}

            <div>
              <label
                htmlFor="resource-schedule"
                className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
              >
                {t('resource.frequency')}
              </label>

              <select
                id="resource-schedule"
                value={schedule}
                onChange={(event) =>
                  setSchedule(event.target.value as Schedule)
                }
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              >
                {schedules.map((item) => (
                  <option key={item.value} value={item.value}>
                    {t(item.labelKey)}
                  </option>
                ))}
              </select>

              <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">
                Cron: {selectedSchedule?.cron}
              </p>
            </div>

            <div className="flex flex-wrap gap-3">
              <button
                type="submit"
                disabled={createMutation.isPending || !templateId}
                className="rounded-lg bg-blue-600 px-5 py-3 font-medium text-white hover:bg-blue-700 disabled:opacity-50"
              >
                {createMutation.isPending
                  ? 'Создание...'
                  : t('common.add')}
              </button>

              <button
                type="button"
                onClick={() => setIsFormOpen(false)}
                className="rounded-lg border border-gray-300 px-5 py-3 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-gray-800"
              >
                {t('common.cancel')}
              </button>
            </div>
          </form>
        </section>
      )}

      <section className="mb-6 rounded-xl border border-gray-200 bg-white p-5 dark:border-gray-800 dark:bg-gray-900">
        <div className="mb-4">
          <label
            htmlFor="resource-search"
            className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
          >
            {t('home.search')}
          </label>

          <input
            id="resource-search"
            type="text"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder={t('home.searchPlaceholder')}
            className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
          />
        </div>

        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label
              htmlFor="template-filter"
              className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
            >
              {t('home.filterTemplate')}
            </label>

            <select
              id="template-filter"
              value={templateFilter}
              onChange={(event) => setTemplateFilter(event.target.value)}
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            >
              <option value="all">{t('home.allTemplates')}</option>

              {templates.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label
              htmlFor="schedule-filter"
              className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
            >
              {t('home.filterSchedule')}
            </label>

            <select
              id="schedule-filter"
              value={scheduleFilter}
              onChange={(event) => setScheduleFilter(event.target.value)}
              className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
            >
              <option value="all">{t('home.allSchedules')}</option>

              {schedules.map((item) => (
                <option key={item.value} value={item.value}>
                  {t(item.labelKey)}
                </option>
              ))}
            </select>
          </div>
        </div>

        {hasActiveFilters && (
          <button
            type="button"
            onClick={resetFilters}
            className="mt-4 text-sm font-medium text-blue-600 hover:underline dark:text-blue-400"
          >
            {t('home.resetFilters')}
          </button>
        )}
      </section>

      {isLoading && (
        <p className="py-8 text-center text-gray-500">
          Загрузка ресурсов...
        </p>
      )}

      {hasError && (
        <div className="mb-6 rounded-lg bg-red-50 p-4 text-red-700 dark:bg-red-950 dark:text-red-300">
          Не удалось загрузить данные. Проверь подключение к серверу и авторизацию.
          <button
            type="button"
            onClick={() => {
              templatesQuery.refetch()
              resourcesQuery.refetch()
            }}
            className="ml-2 font-semibold underline"
          >
            Повторить
          </button>
        </div>
      )}

      {!isLoading && !hasError && (
        <>
          <div className="mb-3 text-sm text-gray-500 dark:text-gray-400">
            {t('home.resourcesFound')}: {filteredResources.length}
          </div>

          <div className="overflow-x-auto rounded-xl border border-gray-200 dark:border-gray-800">
            <table className="w-full min-w-[1000px] text-left">
              <thead className="bg-gray-100 dark:bg-gray-900">
                <tr>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.template')}
                  </th>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.resource')}
                  </th>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.lastCheck')}
                  </th>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.lastChanged')}
                  </th>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.schedule')}
                  </th>
                  <th className="px-5 py-4 text-sm font-semibold text-gray-700 dark:text-gray-300">
                    {t('home.actions')}
                  </th>
                </tr>
              </thead>

              <tbody>
                {filteredResources.length === 0 ? (
                  <tr>
                    <td
                      colSpan={6}
                      className="px-5 py-12 text-center text-gray-500 dark:text-gray-400"
                    >
                      {resources.length === 0
                        ? t('home.empty')
                        : t('home.noResults')}
                    </td>
                  </tr>
                ) : (
                  filteredResources.map((resource) => {
                    const template = templates.find(
                      (item) => item.id === resource.templateId,
                    )

                    return (
                      <tr
                        key={resource.id}
                        className="border-t border-gray-200 dark:border-gray-800"
                      >
                        <td className="px-5 py-4 text-gray-900 dark:text-white">
                          {template?.name ?? resource.templateId}
                        </td>

                        <td className="px-5 py-4">
                          <Link
                            to={`/tracked-resource/${resource.id}`}
                            className="break-all font-medium text-blue-600 hover:underline dark:text-blue-400"
                          >
                            {resource.fileUrl}
                          </Link>
                        </td>

                        <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                          {formatDate(
                            resource.lastObservationAt,
                            t('home.notChecked'),
                          )}
                        </td>

                        <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                          {formatDate(
                            resource.lastChangeAt,
                            t('home.noData'),
                          )}
                        </td>

                        <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                          <div>
                            {getScheduleLabel(resource.cronExpression)}
                          </div>
                          <div className="mt-1 text-xs text-gray-400">
                            {resource.cronExpression}
                          </div>
                        </td>

                        <td className="px-5 py-4">
                          <button
                            type="button"
                            onClick={() => handleDeleteResource(resource.id)}
                            disabled={deleteMutation.isPending}
                            className="text-sm font-medium text-red-500 hover:text-red-700 disabled:opacity-50"
                          >
                            {t('common.delete')}
                          </button>
                        </td>
                      </tr>
                    )
                  })
                )}
              </tbody>
            </table>
          </div>
        </>
      )}
    </main>
  )
}
