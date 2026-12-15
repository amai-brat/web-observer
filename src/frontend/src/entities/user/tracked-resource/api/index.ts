import { api } from '../../../../shared/api/axios'

export type ResourceDiscriminator = 'file' | 'youtube_playlist'

export interface Template {
  id: number
  name: string
  description: string
  supportsStorage: boolean
  discriminator: ResourceDiscriminator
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

export interface TrackedResourceDetailsBase extends TrackedResource {
  nextRunAt: string | null
  saveToStorage: boolean | null
}

export interface FileTrackedResourceDetails extends TrackedResourceDetailsBase {
  $type: 'file'
  fileUrl: string
}

export interface VideoState {
  id: string
  savedAt: string
  videoId: string
  title: string
  description: string
  thumbnailUrl: string
  publishedAt: string | null
  videoOwnerChannelTitle: string | null
  status: string
}

export interface PlaylistUnavailableVideo {
  videoId: string
  savedVideoState: VideoState | null
  currentVideoState: VideoState
}

export interface YoutubePlaylistTrackedResourceDetails extends TrackedResourceDetailsBase {
  $type: 'youtube_playlist'
  playlistUrl: string
  playlistName: string | null
  unavailableVideos: PlaylistUnavailableVideo[]
}

export type TrackedResourceDetails =
  | FileTrackedResourceDetails
  | YoutubePlaylistTrackedResourceDetails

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

export interface CreateYoutubePlaylistTrackedResourceRequest {
  $type: 'youtube_playlist'
  templateId: number
  cronExpression: string
  saveToStorage?: boolean | null
  playlistUrl: string
}

export type CreateTrackedResourceRequest =
  | CreateFileTrackedResourceRequest
  | CreateYoutubePlaylistTrackedResourceRequest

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
): Promise<TrackedResourceDetails> => {
  const { data } = await api.get<TrackedResourceDetails>(
    `/api/v1/tracked-resources/${id}`,
  )
  return data
}

export const createTrackedResource = async (
  request: CreateTrackedResourceRequest,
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

export interface PlaylistSnapshotSummary {
  $type: 'youtube_playlist'
  videoCount: number
  unavailableVideoCount: number
}

export interface FileDiffSummary {
  $type: 'file'
  contentChanged: boolean
}

export interface PlaylistDiffSummary {
  $type: 'youtube_playlist'
  added: number
  removed: number
  changed: number
  unavailable: number
}

export interface ObservationListItem {
  id: string
  occuredAt: string
  snapshotSummary: FileSnapshotSummary | PlaylistSnapshotSummary
  diffSummary: FileDiffSummary | PlaylistDiffSummary | null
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

export interface PlaylistChangedVideo {
  previous: VideoState
  current: VideoState
}

export interface PlaylistUnavailableChange {
  saved: VideoState | null
  current: VideoState
}

export interface PlaylistDiffPayload {
  $type: 'youtube_playlist'
  added: VideoState[]
  removed: VideoState[]
  changed: PlaylistChangedVideo[]
  unavailable: PlaylistUnavailableChange[]
}

export interface GetDiffResponse {
  observationId: string
  firstObservationId: string
  payload: FileDiffPayload | PlaylistDiffPayload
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

export interface PlaylistSnapshotResponse {
  $type: 'youtube_playlist'
  videos: VideoState[]
  observationId: string
  occuredAt: string
}

export type SnapshotJsonResponse =
  | FileSnapshotResponse
  | PlaylistSnapshotResponse

export const getDiff = async (
  id: string,
  observationId: string,
): Promise<GetDiffResponse> => {
  const { data } = await api.get<GetDiffResponse>(
    `/api/v1/tracked-resources/${id}/observations/${observationId}/diff`,
  )

  if (data.payload.$type === 'youtube_playlist') {
    // The backend serializes empty slices as null.
    return {
      ...data,
      payload: {
        ...data.payload,
        added: data.payload.added ?? [],
        removed: data.payload.removed ?? [],
        changed: data.payload.changed ?? [],
        unavailable: data.payload.unavailable ?? [],
      },
    }
  }

  return data
}

export const getSnapshot = async (
  id: string,
  observationId: string,
): Promise<SnapshotJsonResponse> => {
  const { data } = await api.get<SnapshotJsonResponse>(
    `/api/v1/tracked-resources/${id}/observations/${observationId}/snapshot`,
  )
  return data
}
