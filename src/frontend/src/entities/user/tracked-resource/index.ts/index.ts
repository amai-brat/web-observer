
import { api } from '../../../../shared/api/axios'

export interface Template {
  id: number
  name: string
  description: string
  supportsStorage: boolean
  discriminator: string
  trigger: string
  triggerDescription: string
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

export interface TrackedResourcesResponse {
  items: TrackedResource[]
  page: number
  pageSize: number
  totalCount: number
}

export interface FileTrackedResourceDetails extends TrackedResource {
  saveToStorage: boolean
  fileUrl: string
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
