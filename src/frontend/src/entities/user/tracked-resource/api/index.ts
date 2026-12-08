
import { api } from '../../../../shared/api/axios'

export interface Template {
  id: number
  name: string
  description: string
  supportsStorage: boolean
  discriminator: string
}

export interface TemplatesResponse {
  templates: Template[]
}

export interface TrackedResource {
  id: string
  templateId: number
  cronExpression: string
  startedAt: string
  endedAt: string | null
  lastChangeAt: string | null
  lastObservationAt: string | null
}

export interface FileTrackedResourceDetails extends TrackedResource {
  saveToStorage: boolean
  fileUrl: string
}

export interface TrackedResourcesResponse {
  items: TrackedResource[]
  page: number
  pageSize: number
  totalCount: number
}

export interface CreateFileTrackedResourceRequest {
  $type: 'file'
  templateId: number
  cronExpression: string
  saveToStorage?: boolean | null
  fileUrl: string
}

export interface CreateTrackedResourceResponse {
  id: string
}

export const getTemplates = async (): Promise<TemplatesResponse> => {
  const { data } = await api.get<TemplatesResponse>('/api/v1/templates')
  return data
}

export const getTrackedResources = async (
  page = 1,
  pageSize = 20,
): Promise<TrackedResourcesResponse> => {
  const { data } = await api.get<TrackedResourcesResponse>(
    '/api/v1/tracked-resources',
    { params: { page, pageSize } },
  )
  return data
}

export const getTrackedResource = async (
  id: string,
): Promise<FileTrackedResourceDetails> => {
  const { data } = await api.get<FileTrackedResourceDetails>(
    `/api/v1/tracked-resources/${id}`,
  )
  return data
}

export const createTrackedResource = async (
  request: CreateFileTrackedResourceRequest,
): Promise<CreateTrackedResourceResponse> => {
  const { data } = await api.post<CreateTrackedResourceResponse>(
    '/api/v1/tracked-resources',
    request,
  )
  return data
}

export const deleteTrackedResource = async (id: string): Promise<void> => {
  await api.delete(`/api/v1/tracked-resources/${id}`)
}

export const updateTrackedResourceSchedule = async (
  id: string,
  cronExpression: string,
): Promise<void> => {
  await api.patch(`/api/v1/tracked-resources/${id}`, {
    cronExpression,
  })
}

export interface FileSnapshotSummary {
  $type: 'file'
  sha256Sum: string
  length: number
}

export interface FileDiffSummary {
  $type: 'file'
  contentChanged: boolean
}

export interface ObservationListItem {
  id: string
  occuredAt: string
  snapshotSummary: FileSnapshotSummary
  diffSummary: FileDiffSummary | null
}

export interface ObservationsResponse {
  items: ObservationListItem[]
  page: number
  pageSize: number
  totalCount: number
}

export const getObservations = async (
  id: string,
  page = 1,
  pageSize = 10,
): Promise<ObservationsResponse> => {
  const { data } = await api.get<ObservationsResponse>(
    `/api/v1/tracked-resources/${id}/observations`,
    { params: { page, pageSize } },
  )

  return data
}

export interface FileDiffPayload {
  $type: 'file'
  contentChanged: boolean
  etagChangedFrom: string | null
  etagChangedTo: string | null
  sha256ChangedFrom: string | null
  sha256ChangedTo: string | null
}

export interface GetDiffResponse {
  observationId: string
  firstObservationId: string
  payload: FileDiffPayload
}

export interface FileSnapshotResponse {
  $type: 'file'
  etag: string | null
  sha256Sum: string
  length: number
  presignedUrl: string
  observationId: string
  occuredAt: string
}

export type SnapshotResult =
  | { kind: 'json'; data: FileSnapshotResponse }
  | { kind: 'file'; blob: Blob; filename: string }

export const getDiff = async (
  id: string,
  observationId: string,
): Promise<GetDiffResponse> => {
  const { data } = await api.get<GetDiffResponse>(
    `/api/v1/tracked-resources/${id}/observations/${observationId}/diff`,
  )
  return data
}

export const getSnapshot = async (
  id: string,
  observationId: string,
): Promise<SnapshotResult> => {
  const response = await api.get<Blob>(
    `/api/v1/tracked-resources/${id}/observations/${observationId}/snapshot`,
    { responseType: 'blob' },
  )

  const contentType = String(response.headers['content-type'] ?? '')
  if (contentType.includes('application/json')) {
    const data = JSON.parse(await response.data.text()) as FileSnapshotResponse
    return { kind: 'json', data }
  }

  const disposition = response.headers['content-disposition'] ?? ''
  const filenameMatch = disposition.match(/filename\*?=(?:UTF-8''|")?([^";]+)/i)
  const filename = filenameMatch?.[1]
    ? decodeURIComponent(filenameMatch[1].replace(/"$/, ''))
    : 'snapshot'

  return { kind: 'file', blob: response.data, filename }
}