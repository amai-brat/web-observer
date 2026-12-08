
import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'react-toastify'
import { useTranslation } from 'react-i18next'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import {
  getTrackedResource,
  getTemplates,
  getObservations,
  getDiff,
  getSnapshot,
  updateTrackedResourceSchedule,
} from '../../entities/user/tracked-resource/api'

const schedules = [
  { value: 'day', cron: '0 0 * * *' },
  { value: 'week', cron: '0 0 * * 0' },
  { value: 'month', cron: '0 0 1 * *' },
] as const

type Schedule = (typeof schedules)[number]['value']

function getScheduleFromCron(cron: string): Schedule | null {
  return schedules.find((item) => item.cron === cron)?.value ?? null
}

function formatDate(value: string | null, fallback: string) {
  if (!value) return fallback
  return new Date(value).toLocaleString()
}

export default function TrackedResourcePage() {
  const { t, i18n } = useTranslation()
  const { id } = useParams<{ id: string }>()
  const queryClient = useQueryClient()

  const [schedule, setSchedule] = useState<Schedule | null>('day')
  const [observationsPage, setObservationsPage] = useState(1)
  const [activeObservation, setActiveObservation] = useState<{
    id: string
    type: 'diff' | 'snapshot'
  } | null>(null)

  const resourceQuery = useQuery({
    queryKey: ['tracked-resource', id],
    queryFn: () => getTrackedResource(id!),
    enabled: Boolean(id),
  })

  const templatesQuery = useQuery({
    queryKey: ['templates'],
    queryFn: getTemplates,
  })

  const observationsQuery = useQuery({
    queryKey: ['observations', id, observationsPage],
    queryFn: () => getObservations(id!, observationsPage, 10),
    enabled: Boolean(id),
  })

  const diffQuery = useQuery({
    queryKey: ['observation-diff', id, activeObservation?.id],
    queryFn: () => getDiff(id!, activeObservation!.id),
    enabled: Boolean(id && activeObservation?.type === 'diff'),
  })

  const snapshotQuery = useQuery({
    queryKey: ['observation-snapshot', id, activeObservation?.id],
    queryFn: () => getSnapshot(id!, activeObservation!.id),
    enabled: Boolean(id && activeObservation?.type === 'snapshot'),
  })

  const resource = resourceQuery.data
  const templates = templatesQuery.data?.templates ?? []

  useEffect(() => {
    if (resource) {
      setSchedule(getScheduleFromCron(resource.cronExpression))
    }
  }, [resource])

  const selectedSchedule = schedules.find(
    (item) => item.value === schedule,
  )

  const updateMutation = useMutation({
    mutationFn: () => {
      if (!selectedSchedule) {
        throw new Error('No supported schedule selected')
      }

      return updateTrackedResourceSchedule(id!, selectedSchedule.cron)
    },

    onSuccess: async () => {
      await queryClient.invalidateQueries({
        queryKey: ['tracked-resource', id],
      })

      await queryClient.invalidateQueries({
        queryKey: ['tracked-resources'],
      })

      toast.success(t('resource.scheduleSuccess'))
    },

    onError: () => {
      toast.error(
        i18n.language === 'ru'
          ? 'Не удалось изменить расписание'
          : 'Could not update the schedule',
      )
    },
  })

  if (resourceQuery.isLoading || templatesQuery.isLoading) {
    return (
      <main className="mx-auto min-h-screen max-w-7xl px-6 py-10">
        <p className="text-gray-500 dark:text-gray-400">
          {i18n.language === 'ru'
            ? 'Загрузка ресурса...'
            : 'Loading resource...'}
        </p>
      </main>
    )
  }

  if (resourceQuery.isError || !resource) {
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

  const template = templates.find(
    (item) => item.id === resource.templateId,
  )

  const dateLocale = i18n.language === 'ru' ? 'ru-RU' : 'en-US'

  const totalPages = Math.ceil(
    (observationsQuery.data?.totalCount ?? 0) / 10,
  )

  return (
    <main className="mx-auto min-h-screen max-w-7xl px-6 py-8">
      <Link
        to="/home"
        className="mb-6 inline-flex text-sm text-blue-600 hover:underline dark:text-blue-400"
      >
        ← {t('common.back')} {t('header.resources').toLowerCase()}
      </Link>

      <div className="mb-8">
        <h1 className="break-all text-3xl font-bold text-gray-900 dark:text-white">
          {resource.fileUrl}
        </h1>

        <a
          href={resource.fileUrl}
          target="_blank"
          rel="noreferrer"
          className="mt-2 inline-block break-all text-blue-600 hover:underline dark:text-blue-400"
        >
          {resource.fileUrl}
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
              {template?.name ?? resource.templateId}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              ID
            </p>
            <p className="mt-1 break-all font-medium text-gray-900 dark:text-white">
              {resource.id}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.lastCheck')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {formatDate(resource.lastObservationAt, t('home.notChecked'))}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {t('resource.lastChanged')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {formatDate(resource.lastChangeAt, t('home.noData'))}
            </p>
          </div>

          <div>
            <p className="text-sm text-gray-500 dark:text-gray-400">
              {i18n.language === 'ru' ? 'Создан' : 'Created'}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {new Date(resource.startedAt).toLocaleString(dateLocale)}
            </p>
          </div>

          {resource.endedAt && (
            <div>
              <p className="text-sm text-gray-500 dark:text-gray-400">
                {i18n.language === 'ru' ? 'Завершён' : 'Ended'}
              </p>
              <p className="mt-1 font-medium text-gray-900 dark:text-white">
                {new Date(resource.endedAt).toLocaleString(dateLocale)}
              </p>
            </div>
          )}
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
            value={schedule ?? ''}
            onChange={(event) =>
              setSchedule(
                event.target.value
                  ? (event.target.value as Schedule)
                  : null,
              )
            }
            className="w-full rounded-lg border border-gray-300 bg-white px-4 py-3 text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-950 dark:text-white"
          >
            <option value="" disabled>
              {i18n.language === 'ru'
                ? 'Неизвестное расписание — выберите новое'
                : 'Unknown schedule — select a new one'}
            </option>

            {schedules.map((item) => (
              <option key={item.value} value={item.value}>
                {t(`schedule.${item.value}`)}
              </option>
            ))}
          </select>

          <p className="mt-3 text-sm text-gray-500 dark:text-gray-400">
            Cron: {selectedSchedule?.cron ?? resource.cronExpression}
          </p>

          {!selectedSchedule && (
            <p className="mt-2 text-sm text-amber-600 dark:text-amber-400">
              {i18n.language === 'ru'
                ? 'Текущее расписание не поддерживается редактором. Выберите новое, только если хотите его изменить.'
                : 'The current schedule is not supported by this editor. Select a new one only if you want to change it.'}
            </p>
          )}

          <button
            type="button"
            onClick={() => updateMutation.mutate()}
            disabled={
              updateMutation.isPending ||
              !selectedSchedule ||
              selectedSchedule.cron === resource.cronExpression
            }
            className="mt-5 rounded-lg bg-blue-600 px-5 py-3 font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {updateMutation.isPending
              ? i18n.language === 'ru'
                ? 'Сохранение...'
                : 'Saving...'
              : t('resource.saveSchedule')}
          </button>
        </div>
      </section>

      <section className="rounded-xl border border-gray-200 bg-white p-6 dark:border-gray-700 dark:bg-gray-900">
        <h2 className="mb-5 text-xl font-semibold text-gray-900 dark:text-white">
          {t('resource.history')}
        </h2>

        {observationsQuery.isLoading && (
          <p className="py-6 text-center text-gray-500 dark:text-gray-400">
            {i18n.language === 'ru'
              ? 'Загрузка истории...'
              : 'Loading history...'}
          </p>
        )}

        {observationsQuery.isError && (
          <p className="py-6 text-center text-red-500">
            {i18n.language === 'ru'
              ? 'Не удалось загрузить историю'
              : 'Could not load history'}
          </p>
        )}

        {observationsQuery.data && (
          <>
            {observationsQuery.data.items.length === 0 ? (
              <p className="py-8 text-center text-gray-500 dark:text-gray-400">
                {t('resource.historyEmpty')}
              </p>
            ) : (
              <div className="space-y-4">
                {observationsQuery.data.items.map((item) => (
                  <article
                    key={item.id}
                    className="rounded-lg border border-gray-200 p-4 dark:border-gray-700"
                  >
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <p className="font-medium text-gray-900 dark:text-white">
                        {new Date(item.occuredAt).toLocaleString(dateLocale)}
                      </p>

                      <span className="text-sm text-gray-500 dark:text-gray-400">
                        {item.snapshotSummary.length.toLocaleString(dateLocale)} bytes
                      </span>
                    </div>

                    <p className="mt-2 break-all text-xs text-gray-500 dark:text-gray-400">
                      SHA-256: {item.snapshotSummary.sha256Sum}
                    </p>

                    <p className="mt-2 text-sm text-gray-700 dark:text-gray-300">
                      {item.diffSummary
                        ? item.diffSummary.contentChanged
                          ? i18n.language === 'ru'
                            ? 'Обнаружены изменения'
                            : 'Changes detected'
                          : i18n.language === 'ru'
                            ? 'Изменений нет'
                            : 'No changes'
                        : i18n.language === 'ru'
                          ? 'Первое наблюдение'
                          : 'First observation'}
                    </p>

                    <div className="mt-4 flex flex-wrap gap-2">
                      {item.diffSummary && (
                        <button
                          type="button"
                          onClick={() =>
                            setActiveObservation({
                              id: item.id,
                              type: 'diff',
                            })
                          }
                          className="rounded-md border border-gray-300 px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800"
                        >
                          {i18n.language === 'ru'
                            ? 'Показать diff'
                            : 'View diff'}
                        </button>
                      )}

                      <button
                        type="button"
                        onClick={() =>
                          setActiveObservation({
                            id: item.id,
                            type: 'snapshot',
                          })
                        }
                        className="rounded-md border border-gray-300 px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:text-gray-200 dark:hover:bg-gray-800"
                      >
                        {i18n.language === 'ru'
                          ? 'Показать снимок'
                          : 'View snapshot'}
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            )}

            {totalPages > 1 && (
              <div className="mt-6 flex items-center justify-between gap-4">
                <button
                  type="button"
                  onClick={() => setObservationsPage((page) => page - 1)}
                  disabled={observationsPage <= 1}
                  className="rounded-lg border border-gray-300 px-4 py-2 text-sm text-gray-700 disabled:opacity-40 dark:border-gray-700 dark:text-gray-200"
                >
                  {i18n.language === 'ru' ? 'Назад' : 'Previous'}
                </button>

                <span className="text-sm text-gray-500 dark:text-gray-400">
                  {observationsPage} / {totalPages}
                </span>

                <button
                  type="button"
                  onClick={() => setObservationsPage((page) => page + 1)}
                  disabled={observationsPage >= totalPages}
                  className="rounded-lg border border-gray-300 px-4 py-2 text-sm text-gray-700 disabled:opacity-40 dark:border-gray-700 dark:text-gray-200"
                >
                  {i18n.language === 'ru' ? 'Вперёд' : 'Next'}
                </button>
              </div>
            )}
          </>
        )}
      </section>

      {activeObservation && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4"
          role="presentation"
          onClick={() => setActiveObservation(null)}
        >
          <section
            role="dialog"
            aria-modal="true"
            aria-labelledby="observation-modal-title"
            className="max-h-[85vh] w-full max-w-2xl overflow-y-auto rounded-xl border border-gray-200 bg-white p-6 shadow-lg dark:border-gray-700 dark:bg-gray-900"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="mb-5 flex items-center justify-between gap-4">
              <h2
                id="observation-modal-title"
                className="text-xl font-semibold text-gray-900 dark:text-white"
              >
                {activeObservation.type === 'diff'
                  ? i18n.language === 'ru'
                    ? 'Изменения'
                    : 'Changes'
                  : i18n.language === 'ru'
                    ? 'Снимок ресурса'
                    : 'Resource snapshot'}
              </h2>

              <button
                type="button"
                onClick={() => setActiveObservation(null)}
                className="rounded-md px-3 py-1 text-2xl text-gray-500 hover:bg-gray-100 dark:hover:bg-gray-800"
                aria-label={i18n.language === 'ru' ? 'Закрыть' : 'Close'}
              >
                ×
              </button>
            </div>

            {activeObservation.type === 'diff' && (
              <>
                {diffQuery.isLoading && (
                  <p className="text-gray-500">
                    {i18n.language === 'ru'
                      ? 'Загрузка изменений...'
                      : 'Loading changes...'}
                  </p>
                )}

                {diffQuery.isError && (
                  <p className="text-red-500">
                    {i18n.language === 'ru'
                      ? 'Не удалось загрузить изменения'
                      : 'Could not load changes'}
                  </p>
                )}

                {diffQuery.data && (
                  <div className="space-y-4 text-sm text-gray-700 dark:text-gray-300">
                    <p>
                      {i18n.language === 'ru'
                        ? 'Содержимое изменилось:'
                        : 'Content changed:'}{' '}
                      <strong>
                        {diffQuery.data.payload.contentChanged
                          ? i18n.language === 'ru'
                            ? 'Да'
                            : 'Yes'
                          : i18n.language === 'ru'
                            ? 'Нет'
                            : 'No'}
                      </strong>
                    </p>

                    <div className="grid gap-3 sm:grid-cols-2">
                      <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                        <p className="mb-2 font-semibold">ETag</p>
                        <p className="break-all">
                          {i18n.language === 'ru' ? 'До' : 'Before'}:{' '}
                          {diffQuery.data.payload.etagChangedFrom ?? '—'}
                        </p>
                        <p className="break-all">
                          {i18n.language === 'ru' ? 'После' : 'After'}:{' '}
                          {diffQuery.data.payload.etagChangedTo ?? '—'}
                        </p>
                      </div>

                      <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                        <p className="mb-2 font-semibold">SHA-256</p>
                        <p className="break-all">
                          {i18n.language === 'ru' ? 'До' : 'Before'}:{' '}
                          {diffQuery.data.payload.sha256ChangedFrom ?? '—'}
                        </p>
                        <p className="break-all">
                          {i18n.language === 'ru' ? 'После' : 'After'}:{' '}
                          {diffQuery.data.payload.sha256ChangedTo ?? '—'}
                        </p>
                      </div>
                    </div>

                    <p className="break-all text-xs text-gray-500">
                      Observation: {diffQuery.data.observationId}
                    </p>
                  </div>
                )}
              </>
            )}

            {activeObservation.type === 'snapshot' && (
              <>
                {snapshotQuery.isLoading && (
                  <p className="text-gray-500">
                    {i18n.language === 'ru'
                      ? 'Загрузка снимка...'
                      : 'Loading snapshot...'}
                  </p>
                )}

                {snapshotQuery.isError && (
                  <p className="text-red-500">
                    {i18n.language === 'ru'
                      ? 'Не удалось загрузить снимок'
                      : 'Could not load snapshot'}
                  </p>
                )}

                {snapshotQuery.data?.kind === 'json' && (
                  <div className="space-y-3 text-sm text-gray-700 dark:text-gray-300">
                    <p className="break-all">
                      SHA-256: {snapshotQuery.data.data.sha256Sum}
                    </p>

                    <p>
                      {i18n.language === 'ru' ? 'Размер' : 'Size'}:{' '}
                      {snapshotQuery.data.data.length.toLocaleString(dateLocale)} bytes
                    </p>

                    <p className="break-all">
                      ETag: {snapshotQuery.data.data.etag ?? '—'}
                    </p>

                    <p>
                      {i18n.language === 'ru'
                        ? 'Время наблюдения'
                        : 'Observed at'}:{' '}
                      {new Date(
                        snapshotQuery.data.data.occuredAt,
                      ).toLocaleString(dateLocale)}
                    </p>

                    <a
                      href={snapshotQuery.data.data.presignedUrl}
                      target="_blank"
                      rel="noreferrer"
                      className="inline-block text-blue-600 hover:underline dark:text-blue-400"
                    >
                      {i18n.language === 'ru'
                        ? 'Открыть сохранённый файл'
                        : 'Open stored file'}
                    </a>
                  </div>
                )}

                {snapshotQuery.data?.kind === 'file' && (
                  <div className="space-y-3 text-sm text-gray-700 dark:text-gray-300">
                    <p>
                      {i18n.language === 'ru'
                        ? 'Снимок возвращён как файл.'
                        : 'The snapshot was returned as a file.'}
                    </p>

                    <button
                      type="button"
                      onClick={() => {
                        const snapshot = snapshotQuery.data

                        if (!snapshot || snapshot.kind !== 'file') return

                        const url = URL.createObjectURL(snapshot.blob)
                        const link = document.createElement('a')

                        link.href = url
                        link.download = snapshot.filename
                        link.click()

                        URL.revokeObjectURL(url)
                      }}
                      className="rounded-md bg-blue-600 px-4 py-2 font-medium text-white hover:bg-blue-700"
                    >
                      {i18n.language === 'ru'
                        ? 'Скачать снимок'
                        : 'Download snapshot'}
                    </button>
                  </div>
                )}
              </>
            )}
          </section>
        </div>
      )}
    </main>
  )
}
