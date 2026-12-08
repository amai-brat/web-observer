
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { toast } from 'react-toastify'

import {
  useTrackedResourceStore,
  type Schedule,
} from '../../entities/user/tracked-resource/model/store'

const templates = [
  {
    id: 'file',
    name: 'File',
  },
]

const schedules: {
  value: Schedule
  labelKey: string
  cron: string
}[] = [
  {
    value: 'day',
    labelKey: 'schedule.day',
    cron: '0 0 * * *',
  },
  {
    value: 'week',
    labelKey: 'schedule.week',
    cron: '0 0 * * 0',
  },
  {
    value: 'month',
    labelKey: 'schedule.month',
    cron: '0 0 1 * *',
  },
]

export default function HomePage() {
  const { t } = useTranslation()

  const resources = useTrackedResourceStore(
    (state) => state.resources,
  )

  const addResource = useTrackedResourceStore(
    (state) => state.addResource,
  )

  const deleteResource = useTrackedResourceStore(
    (state) => state.deleteResource,
  )

  const [isFormOpen, setIsFormOpen] = useState(false)
  const [template, setTemplate] = useState('file')
  const [name, setName] = useState('')
  const [url, setUrl] = useState('')
  const [schedule, setSchedule] = useState<Schedule>('day')

  const [search, setSearch] = useState('')
  const [templateFilter, setTemplateFilter] = useState('all')
  const [scheduleFilter, setScheduleFilter] = useState('all')

  const selectedSchedule = schedules.find(
    (item) => item.value === schedule,
  )

  const filteredResources = resources.filter((resource) => {
    const searchValue = search.trim().toLowerCase()

    const matchesSearch =
      resource.name.toLowerCase().includes(searchValue) ||
      resource.url.toLowerCase().includes(searchValue)

    const matchesTemplate =
      templateFilter === 'all' ||
      resource.template.toLowerCase() === templateFilter.toLowerCase()

    const matchesSchedule =
      scheduleFilter === 'all' ||
      resource.schedule === scheduleFilter

    return matchesSearch && matchesTemplate && matchesSchedule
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

  const handleAddResource = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    if (!selectedSchedule) return

    const selectedTemplate = templates.find(
      (item) => item.id === template,
    )

    addResource({
      id: Date.now(),
      template: selectedTemplate?.name ?? 'File',
      name,
      url,
      schedule,
      cron: selectedSchedule.cron,
      lastCheck: t('home.notChecked'),
      lastChanged: t('home.noData'),
    })

    setName('')
    setUrl('')
    setTemplate('file')
    setSchedule('day')
    setIsFormOpen(false)

    toast.success(t('home.addSuccess'))
  }

  const handleDeleteResource = (id: number) => {
    const confirmed = window.confirm(t('home.deleteConfirm'))

    if (confirmed) {
      deleteResource(id)
      toast.success(t('home.deleteSuccess'))
    }
  }

  const getScheduleLabel = (value: Schedule) => {
    const item = schedules.find(
      (scheduleItem) => scheduleItem.value === value,
    )

    return item ? t(item.labelKey) : value
  }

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
          onClick={() => setIsFormOpen(true)}
          className="rounded-lg bg-blue-600 px-5 py-3 font-medium text-white transition hover:bg-blue-700"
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
                value={template}
                onChange={(event) => setTemplate(event.target.value)}
                required
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              >
                {templates.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label
                htmlFor="resource-name"
                className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
              >
                {t('home.resourceName')}
              </label>

              <input
                id="resource-name"
                type="text"
                value={name}
                onChange={(event) => setName(event.target.value)}
                placeholder={t('home.namePlaceholder')}
                required
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              />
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
                placeholder="https://example.com"
                required
                className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
              />
            </div>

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
                className="rounded-lg bg-blue-600 px-5 py-3 font-medium text-white hover:bg-blue-700"
              >
                {t('common.add')}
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

      {/* Поиск и фильтры */}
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
                <option key={item.id} value={item.name}>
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

                  {resources.length === 0 && (
                    <>
                      <br />
                      {t('home.emptyHint')}
                    </>
                  )}
                </td>
              </tr>
            ) : (
              filteredResources.map((resource) => (
                <tr
                  key={resource.id}
                  className="border-t border-gray-200 dark:border-gray-800"
                >
                  <td className="px-5 py-4 text-gray-900 dark:text-white">
                    {resource.template}
                  </td>

                  <td className="px-5 py-4">
                    <Link
                      to={`/tracked-resource/${resource.id}`}
                      className="font-medium text-blue-600 hover:underline dark:text-blue-400"
                    >
                      {resource.name}
                    </Link>

                    <div className="mt-1">
                      <a
                        href={resource.url}
                        target="_blank"
                        rel="noreferrer"
                        className="text-sm text-gray-500 hover:text-blue-600 dark:text-gray-400"
                      >
                        {resource.url}
                      </a>
                    </div>
                  </td>

                  <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                    {resource.lastCheck}
                  </td>

                  <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                    {resource.lastChanged}
                  </td>

                  <td className="px-5 py-4 text-gray-600 dark:text-gray-300">
                    <div>{getScheduleLabel(resource.schedule)}</div>

                    <div className="mt-1 text-xs text-gray-400">
                      {resource.cron}
                    </div>
                  </td>

                  <td className="px-5 py-4">
                    <button
                      type="button"
                      onClick={() => handleDeleteResource(resource.id)}
                      className="text-sm font-medium text-red-500 hover:text-red-700"
                    >
                      {t('common.delete')}
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </main>
  )
}
