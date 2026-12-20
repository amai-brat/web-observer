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
import type {
  HtmlElementSelector,
  TrackedResourceDetails,
} from '../../entities/user/tracked-resource/api'

const schedules = [
  { value: 'day', cron: '0 0 * * *' },
  { value: 'week', cron: '0 0 * * 0' },
  { value: 'month', cron: '0 0 1 * *' },
] as const

type Schedule = (typeof schedules)[number]['value']

const selectorLabelKeys: Record<HtmlElementSelector, string> = {
  innerHTML: 'home.selectorInnerHTML',
  outerHTML: 'home.selectorOuterHTML',
  textContent: 'home.selectorTextContent',
}

function getScheduleFromCron(cron: string): Schedule | null {
  return schedules.find((item) => item.cron === cron)?.value ?? null
}

function formatDate(value: string | null, fallback: string) {
  if (!value) return fallback
  return new Date(value).toLocaleString()
}

function getResourceUrl(resource: TrackedResourceDetails): string {
  switch (resource.$type) {
    case 'file':
      return resource.fileUrl
    case 'youtube_playlist':
      return resource.playlistUrl
    case 'html_element':
      return resource.pageUrl
  }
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
        t('resource.updateScheduleError'),
      )
    },
  })

  if (resourceQuery.isLoading || templatesQuery.isLoading) {
    return (
      <main className="mx-auto min-h-screen max-w-7xl px-6 py-10">
        <p className="text-gray-500 dark:text-gray-400">
          {t('resource.loadingResource')}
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

  const dateLocale = i18n.resolvedLanguage ?? i18n.language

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
          {resource.$type === 'youtube_playlist'
            ? resource.playlistName ?? resource.playlistUrl
            : getResourceUrl(resource)}
        </h1>

        <a
          href={getResourceUrl(resource)}
          target="_blank"
          rel="noreferrer"
          className="mt-2 inline-block break-all text-blue-600 hover:underline dark:text-blue-400"
        >
          {getResourceUrl(resource)}
        </a>
      </div>

      {resource.$type === 'youtube_playlist' && (
        <section className="mb-8 rounded-xl border border-gray-200 bg-white p-6 dark:border-gray-700 dark:bg-gray-900">
          <h2 className="mb-5 text-xl font-semibold text-gray-900 dark:text-white">
            {t('resource.unavailableVideos')}
          </h2>
          {resource.unavailableVideos.length === 0 ? (
            <p className="text-gray-500 dark:text-gray-400">{t('resource.noUnavailableVideos')}</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full min-w-[720px] text-left text-sm">
                <thead className="bg-gray-100 dark:bg-gray-800">
                  <tr>
                    <th className="px-4 py-3">{t('resource.video')}</th>
                    <th className="px-4 py-3">{t('resource.currentVersion')}</th>
                    <th className="px-4 py-3">{t('resource.savedVersion')}</th>
                    <th className="px-4 py-3">{t('resource.archive')}</th>
                  </tr>
                </thead>
                <tbody>
                  {resource.unavailableVideos.map((video) => (
                    <tr key={video.videoId} className="border-t border-gray-200 align-top dark:border-gray-700">
                      <td className="px-4 py-4">
                        <a className="font-medium text-blue-600 hover:underline dark:text-blue-400" href={`https://www.youtube.com/watch?v=${encodeURIComponent(video.videoId)}`} target="_blank" rel="noreferrer">
                          {video.currentVideoState.title || video.videoId}
                        </a>
                        <p className="mt-1 break-all text-xs text-gray-500">{video.videoId}</p>
                      </td>
                      <td className="px-4 py-4 text-gray-700 dark:text-gray-300">
                        <p>{video.currentVideoState.status}</p>
                        {video.currentVideoState.videoOwnerChannelTitle && <p className="mt-1 text-xs text-gray-500">{video.currentVideoState.videoOwnerChannelTitle}</p>}
                      </td>
                      <td className="px-4 py-4 text-gray-700 dark:text-gray-300">
                        {video.savedVideoState ? (
                          <>
                            <p className="font-medium">{video.savedVideoState.title || video.videoId}</p>
                            <p className="mt-1">{video.savedVideoState.status}</p>
                            <p className="mt-1 text-xs text-gray-500">{new Date(video.savedVideoState.savedAt).toLocaleString(dateLocale)}</p>
                          </>
                        ) : <span className="text-gray-500">{t('resource.noSavedVersion')}</span>}
                      </td>
                      <td className="px-4 py-4">
                        <a className="text-blue-600 hover:underline dark:text-blue-400" href={`https://web.archive.org/web/*/https://www.youtube.com/watch?v=${encodeURIComponent(video.videoId)}`} target="_blank" rel="noreferrer">{t('resource.searchArchive')}</a>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}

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

          {resource.$type === 'html_element' && (
            <>
              <div>
                <p className="text-sm text-gray-500 dark:text-gray-400">
                  XPath
                </p>
                <p className="mt-1 break-all font-medium text-gray-900 dark:text-white">
                  {resource.xpath}
                </p>
              </div>

              <div>
                <p className="text-sm text-gray-500 dark:text-gray-400">
                  {t('home.selector')}
                </p>
                <p className="mt-1 font-medium text-gray-900 dark:text-white">
                  {t(selectorLabelKeys[resource.selector])}
                </p>
              </div>
            </>
          )}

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
              {t('resource.created')}
            </p>
            <p className="mt-1 font-medium text-gray-900 dark:text-white">
              {new Date(resource.startedAt).toLocaleString(dateLocale)}
            </p>
          </div>

          {resource.endedAt && (
            <div>
              <p className="text-sm text-gray-500 dark:text-gray-400">
                {t('resource.ended')}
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
              {t('resource.unknownSchedule')}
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
              {t('resource.unsupportedSchedule')}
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
              ? t('resource.saving')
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
            {t('resource.loadingHistory')}
          </p>
        )}

        {observationsQuery.isError && (
          <p className="py-6 text-center text-red-500">
            {t('resource.loadingHistoryError')}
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
                        {item.snapshotSummary.$type === 'file'
                          ? `${item.snapshotSummary.length.toLocaleString(dateLocale)} bytes`
                          : item.snapshotSummary.$type === 'youtube_playlist'
                            ? t('resource.playlistSnapshotSummary', {
                                videos: item.snapshotSummary.videoCount,
                                unavailable: item.snapshotSummary.unavailableVideoCount,
                              })
                            : `${item.snapshotSummary.length.toLocaleString(dateLocale)} bytes`}
                      </span>
                    </div>

                    {item.snapshotSummary.$type === 'file' && (
                      <p className="mt-2 break-all text-xs text-gray-500 dark:text-gray-400">
                        SHA-256: {item.snapshotSummary.sha256Sum}
                      </p>
                    )}

                    <p className="mt-2 text-sm text-gray-700 dark:text-gray-300">
                      {!item.diffSummary
                        ? t('resource.noChangesOrFirstObservation')
                        : item.diffSummary.$type === 'file'
                          ? item.diffSummary.contentChanged
                            ? t('resource.changesFound')
                            : t('resource.noChanges')
                          : item.diffSummary.$type === 'youtube_playlist'
                            ? t('resource.playlistDiffSummary', {
                                added: item.diffSummary.added,
                                removed: item.diffSummary.removed,
                                changed: item.diffSummary.changed,
                                unavailable: item.diffSummary.unavailable,
                              })
                            : item.diffSummary.contentChanged
                              ? t('resource.changesFound')
                              : t('resource.noChanges')}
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
                          {t('resource.viewDiff')}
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
                        {t('resource.viewSnapshot')}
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
                  {t('resource.previous')}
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
                  {t('resource.next')}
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
                  ? t('resource.changesTitle')
                  : t('resource.snapshotTitle')}
              </h2>

              <button
                type="button"
                onClick={() => setActiveObservation(null)}
                className="rounded-md px-3 py-1 text-2xl text-gray-500 hover:bg-gray-100 dark:hover:bg-gray-800"
                aria-label={t('resource.close')}
              >
                ×
              </button>
            </div>

            {activeObservation.type === 'diff' && (
              <>
                {diffQuery.isLoading && (
                  <p className="text-gray-500">
                    {t('resource.loadingChanges')}
                  </p>
                )}

                {diffQuery.isError && (
                  <p className="text-red-500">
                    {t('resource.loadingChangesError')}
                  </p>
                )}

                {diffQuery.data && (
                  <div className="space-y-4 text-sm text-gray-700 dark:text-gray-300">
                    {diffQuery.data.payload.$type === 'file' && (
                      <>
                        <p>
                          {t('resource.contentChanged')}{' '}
                          <strong>{diffQuery.data.payload.contentChanged ? t('resource.yes') : t('resource.no')}</strong>
                        </p>
                        <div className="grid gap-3 sm:grid-cols-2">
                          <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <p className="mb-2 font-semibold">ETag</p>
                            <p className="break-all">{t('resource.before')}: {diffQuery.data.payload.etagChangedFrom ?? '—'}</p>
                            <p className="break-all">{t('resource.after')}: {diffQuery.data.payload.etagChangedTo ?? '—'}</p>
                          </div>
                          <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <p className="mb-2 font-semibold">SHA-256</p>
                            <p className="break-all">{t('resource.before')}: {diffQuery.data.payload.sha256ChangedFrom ?? '—'}</p>
                            <p className="break-all">{t('resource.after')}: {diffQuery.data.payload.sha256ChangedTo ?? '—'}</p>
                          </div>
                        </div>
                      </>
                    )}

                    {diffQuery.data.payload.$type === 'youtube_playlist' && (
                      <div className="space-y-4">
                        <div className="grid gap-4 sm:grid-cols-2">
                          <section className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <h3 className="mb-2 font-semibold">{t('resource.added')} ({diffQuery.data.payload.added.length})</h3>
                            <ul className="space-y-2">
                              {diffQuery.data.payload.added.map((video) => (
                                <li key={video.id}>
                                  <a
                                    href={`https://www.youtube.com/watch?v=${encodeURIComponent(video.videoId)}`}
                                    target="_blank"
                                    rel="noreferrer"
                                    className="text-blue-600 hover:underline dark:text-blue-400"
                                  >
                                    {video.title || video.videoId}
                                  </a>
                                  <p className="text-xs text-gray-500">{video.videoOwnerChannelTitle ?? video.status}</p>
                                </li>
                              ))}
                            </ul>
                          </section>
                          <section className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <h3 className="mb-2 font-semibold">{t('resource.removed')} ({diffQuery.data.payload.removed.length})</h3>
                            <ul className="space-y-2">
                              {diffQuery.data.payload.removed.map((video) => (
                                <li key={video.id}>
                                  <a
                                    href={`https://www.youtube.com/watch?v=${encodeURIComponent(video.videoId)}`}
                                    target="_blank"
                                    rel="noreferrer"
                                    className="text-blue-600 hover:underline dark:text-blue-400"
                                  >
                                    {video.title || video.videoId}
                                  </a>
                                  <p className="text-xs text-gray-500">{video.videoOwnerChannelTitle ?? video.status}</p>
                                </li>
                              ))}
                            </ul>
                          </section>
                        </div>
                        <section className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                          <h3 className="mb-2 font-semibold">{t('resource.changed')} ({diffQuery.data.payload.changed.length})</h3>
                          <ul className="space-y-3">
                            {diffQuery.data.payload.changed.map(({ previous, current }) => (
                              <li key={`${previous.id}-${current.id}`} className="grid gap-2 sm:grid-cols-2">
                                <p>{t('resource.before')}: {previous.title || previous.videoId} <span className="text-xs text-gray-500">({previous.status})</span></p>
                                <p>{t('resource.after')}: {current.title || current.videoId} <span className="text-xs text-gray-500">({current.status})</span></p>
                              </li>
                            ))}
                          </ul>
                        </section>
                        <section className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                          <h3 className="mb-2 font-semibold">{t('resource.unavailable')} ({diffQuery.data.payload.unavailable.length})</h3>
                          <ul className="space-y-3">
                            {diffQuery.data.payload.unavailable.map(({ saved, current }) => (
                              <li key={current.id}>
                                <p>{current.title || current.videoId} <span className="text-xs text-gray-500">({current.status})</span></p>
                                {saved && <p className="text-xs text-gray-500">{t('resource.savedVersion')}: {saved.title || saved.videoId}</p>}
                              </li>
                            ))}
                          </ul>
                        </section>
                      </div>
                    )}

                    {diffQuery.data.payload.$type === 'html_element' && (
                      <>
                        <p>
                          {t('resource.contentChanged')}{' '}
                          <strong>
                            {diffQuery.data.payload.contentChanged
                              ? t('resource.yes')
                              : t('resource.no')}
                          </strong>
                        </p>

                        <div className="grid gap-3 sm:grid-cols-2">
                          <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <p className="mb-2 font-semibold">SHA-256</p>
                            <p className="break-all">
                              {t('resource.before')}:{' '}
                              {diffQuery.data.payload.sha256ChangedFrom ?? '—'}
                            </p>
                            <p className="break-all">
                              {t('resource.after')}:{' '}
                              {diffQuery.data.payload.sha256ChangedTo ?? '—'}
                            </p>
                          </div>

                          <div className="rounded-lg bg-gray-50 p-3 dark:bg-gray-800">
                            <p className="mb-2 font-semibold">
                              {t('resource.size')}
                            </p>
                            <p>
                              {t('resource.before')}:{' '}
                              {diffQuery.data.payload.lengthChangedFrom ?? '—'}
                            </p>
                            <p>
                              {t('resource.after')}:{' '}
                              {diffQuery.data.payload.lengthChangedTo ?? '—'}
                            </p>
                          </div>
                        </div>
                      </>
                    )}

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
                    {t('resource.loadingSnapshot')}
                  </p>
                )}

                {snapshotQuery.isError && (
                  <p className="text-red-500">
                    {t('resource.loadingSnapshotError')}
                  </p>
                )}

                {snapshotQuery.data && (
                  <div className="space-y-3 text-sm text-gray-700 dark:text-gray-300">
                    {snapshotQuery.data.$type === 'file' && (
                      <>
                        <p className="break-all">SHA-256: {snapshotQuery.data.sha256Sum}</p>
                        <p>{t('resource.size')}: {snapshotQuery.data.length.toLocaleString(dateLocale)} bytes</p>
                        <p className="break-all">ETag: {snapshotQuery.data.etag ?? '—'}</p>
                        <p>
                          {t('resource.observedAt')}:{' '}
                          {new Date(
                            snapshotQuery.data.occuredAt,
                          ).toLocaleString(dateLocale)}
                        </p>
                        {snapshotQuery.data.presignedUrl && (
                          <a href={snapshotQuery.data.presignedUrl} target="_blank" rel="noreferrer" className="inline-block text-blue-600 hover:underline dark:text-blue-400">
                            {t('resource.openStoredFile')}
                          </a>
                        )}
                      </>
                    )}

                    {snapshotQuery.data.$type === 'youtube_playlist' && (
                      <>
                        <p>{t('resource.playlistVideos', { count: snapshotQuery.data.videos.length })}</p>
                        <ul className="max-h-[55vh] space-y-3 overflow-y-auto pr-1">
                          {snapshotQuery.data.videos.map((video) => {
                            const videoUrl = `https://www.youtube.com/watch?v=${encodeURIComponent(video.videoId)}`

                            return (
                              <li
                                key={video.id}
                                className="rounded-lg border border-gray-200 p-3 dark:border-gray-700"
                              >
                                <div className="flex gap-3">
                                  <a
                                    href={videoUrl}
                                    target="_blank"
                                    rel="noreferrer"
                                    className="shrink-0"
                                  >
                                    {video.thumbnailUrl && (
                                      <img
                                        src={video.thumbnailUrl}
                                        alt=""
                                        className="h-16 w-28 rounded object-cover"
                                      />
                                    )}
                                  </a>

                                  <div className="min-w-0 flex-1">
                                    <a
                                      href={videoUrl}
                                      target="_blank"
                                      rel="noreferrer"
                                      className="font-medium text-blue-600 hover:underline dark:text-blue-400"
                                    >
                                      {video.title || video.videoId}
                                    </a>

                                    <p className="mt-1 break-all text-xs text-gray-500">
                                      {video.videoId}
                                    </p>

                                    <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-xs text-gray-500 dark:text-gray-400">
                                      {video.videoOwnerChannelTitle && (
                                        <span>
                                          {t('resource.channel')}: {video.videoOwnerChannelTitle}
                                        </span>
                                      )}
                                      {video.status && (
                                        <span>
                                          {t('resource.status')}: {video.status}
                                        </span>
                                      )}
                                      {video.publishedAt && (
                                        <span>
                                          {t('resource.publishedAt')}: {new Date(video.publishedAt).toLocaleString(dateLocale)}
                                        </span>
                                      )}
                                      {video.savedAt && (
                                        <span>
                                          {t('resource.savedAt')}: {new Date(video.savedAt).toLocaleString(dateLocale)}
                                        </span>
                                      )}
                                    </div>
                                  </div>
                                </div>

                                {video.description && (
                                  <p className="mt-2 whitespace-pre-wrap break-words text-xs text-gray-600 dark:text-gray-400">
                                    {t('resource.description')}: {video.description}
                                  </p>
                                )}
                              </li>
                            )
                          })}
                        </ul>

                        <p>
                          {t('resource.observedAt')}:{' '}
                          {new Date(
                            snapshotQuery.data.occuredAt,
                          ).toLocaleString(dateLocale)}
                        </p>
                      </>
                    )}

                    {snapshotQuery.data.$type === 'html_element' && (
                      <>
                        <p>
                          {t('resource.observedAt')}:{' '}
                          {new Date(
                            snapshotQuery.data.occuredAt,
                          ).toLocaleString(dateLocale)}
                        </p>

                        <p className="break-all">
                          XPath: {snapshotQuery.data.xpath}
                        </p>

                        <p>
                          {t('home.selector')}:{' '}
                          {t(selectorLabelKeys[snapshotQuery.data.selector])}
                        </p>

                        <div>
                          <p className="mb-2 font-semibold">
                            {t('resource.snapshotContent')}
                          </p>

                          <pre className="max-h-72 overflow-auto whitespace-pre-wrap break-all rounded-lg bg-gray-50 p-3 text-xs dark:bg-gray-800">
                            {snapshotQuery.data.content}
                          </pre>
                        </div>
                      </>
                    )}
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
