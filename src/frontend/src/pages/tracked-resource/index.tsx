
import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'react-toastify'
import { useTranslation } from 'react-i18next'

import {
  useTrackedResourceStore,
  type Schedule,
} from '../../entities/user/tracked-resource/model/store'

import { mockObservations } from '../../entities/user/tracked-resource/observation/mock'

const PAGE_SIZE = 4

export default function TrackedResourcePage() {
  const { t, i18n } = useTranslation()

  const { id } = useParams<{ id: string }>()
  const resourceId = Number(id)

  const resource = useTrackedResourceStore((state) =>
    state.resources.find((item) => item.id === resourceId),
  )

  const updateSchedule = useTrackedResourceStore(
    (state) => state.updateSchedule,
  )

  const [schedule, setSchedule] = useState<Schedule>(
    resource?.schedule ?? 'day',
  )

  const [page, setPage] = useState(1)

  const [selectedObservation, setSelectedObservation] =
    useState<number | null>(null)

  const [modalType, setModalType] = useState<'diff' | 'snapshot' | null>(
    null,
  )

  const schedules: {
    value: Schedule
    label: string
    cron: string
  }[] = [
    {
      value: 'day',
      label: t('schedule.day'),
      cron: '0 0 * * *',
    },
    {
      value: 'week',
      label: t('schedule.week'),
      cron: '0 0 * * 0',
    },
    {
      value: 'month',
      label: t('schedule.month'),
      cron: '0 0 1 * *',
    },
  ]

  if (!resource) {
    return (
      <main className="mx-auto min-h-screen max-w-7xl px-6 py-10">
        <h1 className="text-2xl font-bold text-gray-900 dark:text-white">
          {t('resource.notFound')}
        </h1>

        <Link
          to="/home"
          className="mt-6 inline-block rounded-lg bg-blue-600 px-5 py-3 text-white hover:bg-blue-700"
        >
          {t('common.back')}
        </Link>
      </main>
    )
  }

  const observations = mockObservations.filter(
    (item) => item.resourceId === resourceId,
  )

  const totalPages = Math.ceil(observations.length / PAGE_SIZE)

  const currentObservations = observations.slice(
    (page - 1) * PAGE_SIZE,
    page * PAGE_SIZE,
  )

  const selected = observations.find(
    (item) => item.id === selectedObservation,
  )

  const selectedSchedule = schedules.find(
    (item) => item.value === schedule,
  )

  const handleSaveSchedule = () => {
    if (!selectedSchedule) {
      toast.error(
        i18n.language === 'ru'
          ? 'Не удалось определить расписание'
          : 'Could not determine the schedule',
      )
      return
    }

    try {
      updateSchedule(resource.id, schedule, selectedSchedule.cron)

      toast.success(t('resource.scheduleSuccess'))
    } catch {
      toast.error(
        i18n.language === 'ru'
          ? 'Не удалось изменить расписание'
          : 'Could not update the schedule',
      )
    }
  }

  const openModal = (
    observationId: number,
    type: 'diff' | 'snapshot',
  ) => {
    setSelectedObservation(observationId)
    setModalType(type)
  }

  const closeModal = () => {
    setSelectedObservation(null)
    setModalType(null)
  }

  const dateLocale = i18n.language === 'ru' ? 'ru-RU' : 'en-US'

  return (
    <main className="mx-auto min-h-screen max-w-7xl px-6 py-8">
      <Link
        to="/home"
        className="mb-6 inline-flex text-sm text-blue-600 hover:underline dark:text-blue-400"
      >
        ← {t('common.back')} {t('header.resources').toLowerCase()}
      </Link>

      <div className="mb-8">
        <h1 className="text-3xl font-bold text-gray-900 dark:text-white">
          {resource.name}
        </h1>

        <a
          href={resource.url}
          target="_blank"
          rel="noreferrer"
          className="mt-2 inline-block text-blue-600 hover:underline dark:text-blue-400"
        >
          {resource.url}
        </a>
      </div>

      <section className="mb-8 rounded-xl border border-gray-200 bg-white p-6 dark:border-gray-700 dark:bg-gray-900">
        <h2 className="mb-5 text-xl font-semibold text-gray-900 dark:text-white">
          {t('resource.information')}
        </h2>

        <div className="grid gap-6 sm:grid-cols-2">
          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.template')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {resource.template}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.name')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {resource.name}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.lastCheck')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {resource.lastCheck}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.lastChanged')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {resource.lastChanged}
            </p>
          </div>
        </div>
      </section>

      <section className="mb-8 rounded-xl border border-gray-200 bg-white p-6 dark:border-gray-700 dark:bg-gray-900">
        <h2 className="mb-5 text-xl font-semibold text-gray-900 dark:text-white">
          {t('resource.schedule')}
        </h2>

        <div className="max-w-xl">
          <label
            htmlFor="schedule"
            className="mb-2 block text-sm font-medium text-gray-700 dark:text-gray-300"
          >
            {t('resource.frequency')}
          </label>

          <select
            id="schedule"
            value={schedule}
            onChange={(event) =>
              setSchedule(event.target.value as Schedule)
            }
            className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
          >
            {schedules.map((item) => (
              <option key={item.value} value={item.value}>
                {item.label}
              </option>
            ))}
          </select>

          <p className="mt-3 text-sm text-gray-500 dark:text-gray-400">
            Cron: {selectedSchedule?.cron}
          </p>

          <button
            type="button"
            onClick={handleSaveSchedule}
            className="mt-5 rounded-lg bg-blue-600 px-5 py-3 font-medium text-white hover:bg-blue-700"
          >
            {t('resource.saveSchedule')}
          </button>
        </div>
      </section>

      <section className="rounded-xl border border-gray-200 bg-white p-6 dark:border-gray-700 dark:bg-gray-900">
        <h2 className="mb-5 text-xl font-semibold text-gray-900 dark:text-white">
          {t('resource.history')}
        </h2>

        {observations.length === 0 ? (
          <p className="py-8 text-center text-gray-500 dark:text-gray-400">
            {t('resource.historyEmpty')}
          </p>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full min-w-[650px] text-left">
                <thead className="bg-gray-100 dark:bg-gray-800">
                  <tr>
                    <th className="px-4 py-3 text-sm font-semibold">
                      {t('resource.date')}
                    </th>
                    <th className="px-4 py-3 text-sm font-semibold">
                      {t('resource.result')}
                    </th>
                    <th className="px-4 py-3 text-sm font-semibold">
                      Diff
                    </th>
                    <th className="px-4 py-3 text-sm font-semibold">
                      Snapshot
                    </th>
                  </tr>
                </thead>

                <tbody>
                  {currentObservations.map((observation) => (
                    <tr
                      key={observation.id}
                      className="border-t border-gray-200 dark:border-gray-700"
                    >
                      <td className="px-4 py-4 text-sm text-gray-700 dark:text-gray-300">
                        {new Date(observation.createdAt).toLocaleString(
                          dateLocale,
                        )}
                      </td>

                      <td className="px-4 py-4">
                        <span
                          className={
                            observation.hasChanges
                              ? 'text-amber-600'
                              : 'text-green-600'
                          }
                        >
                          {observation.hasChanges
                            ? t('resource.changesFound')
                            : t('resource.noChanges')}
                        </span>
                      </td>

                      <td className="px-4 py-4">
                        <button
                          type="button"
                          onClick={() =>
                            openModal(observation.id, 'diff')
                          }
                          className="text-sm text-blue-600 hover:underline dark:text-blue-400"
                        >
                          {t('resource.view')}
                        </button>
                      </td>

                      <td className="px-4 py-4">
                        <button
                          type="button"
                          onClick={() =>
                            openModal(observation.id, 'snapshot')
                          }
                          className="text-sm text-blue-600 hover:underline dark:text-blue-400"
                        >
                          {t('resource.view')}
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="mt-6 flex flex-wrap items-center justify-between gap-4">
              <p className="text-sm text-gray-500 dark:text-gray-400">
                {t('resource.page')} {page} {t('resource.of')} {totalPages}
              </p>

              <div className="flex gap-2">
                <button
                  type="button"
                  disabled={page === 1}
                  onClick={() => setPage((current) => current - 1)}
                  className="rounded-lg border border-gray-300 px-4 py-2 text-sm disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700"
                >
                  {t('resource.previous')}
                </button>

                <button
                  type="button"
                  disabled={page === totalPages}
                  onClick={() => setPage((current) => current + 1)}
                  className="rounded-lg border border-gray-300 px-4 py-2 text-sm disabled:cursor-not-allowed disabled:opacity-40 dark:border-gray-700"
                >
                  {t('resource.next')}
                </button>
              </div>
            </div>
          </>
        )}
      </section>

      {modalType && selected && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4"
          onClick={closeModal}
        >
          <div
            role="dialog"
            aria-modal="true"
            aria-labelledby="observation-modal-title"
            className="w-full max-w-2xl rounded-xl bg-white p-6 shadow-xl dark:bg-gray-900"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="mb-5 flex items-center justify-between gap-4">
              <h2
                id="observation-modal-title"
                className="text-xl font-semibold text-gray-900 dark:text-white"
              >
                {modalType === 'diff'
                  ? t('resource.diff')
                  : t('resource.snapshot')}
              </h2>

              <button
                type="button"
                onClick={closeModal}
                className="text-2xl text-gray-400 hover:text-gray-700 dark:hover:text-white"
                aria-label={t('resource.close')}
              >
                ×
              </button>
            </div>

            {modalType === 'diff' ? (
              <pre className="max-h-96 overflow-auto whitespace-pre-wrap rounded-lg bg-gray-100 p-4 text-sm text-gray-800 dark:bg-gray-800 dark:text-gray-200">
                {selected.diff}
              </pre>
            ) : (
              <div className="space-y-4">
                <div>
                  <h3 className="mb-2 font-medium text-gray-900 dark:text-white">
                    {t('resource.previousVersion')}
                  </h3>
                  <pre className="whitespace-pre-wrap rounded-lg bg-gray-100 p-4 text-sm text-gray-800 dark:bg-gray-800 dark:text-gray-200">
                    {selected.previousSnapshot}
                  </pre>
                </div>

                <div>
                  <h3 className="mb-2 font-medium text-gray-900 dark:text-white">
                    {t('resource.currentVersion')}
                  </h3>
                  <pre className="whitespace-pre-wrap rounded-lg bg-gray-100 p-4 text-sm text-gray-800 dark:bg-gray-800 dark:text-gray-200">
                    {selected.currentSnapshot}
                  </pre>
                </div>
              </div>
            )}

            <button
              type="button"
              onClick={closeModal}
              className="mt-6 rounded-lg bg-blue-600 px-5 py-3 font-medium text-white hover:bg-blue-700"
            >
              {t('resource.close')}
            </button>
          </div>
        </div>
      )}
    </main>
  )
}
