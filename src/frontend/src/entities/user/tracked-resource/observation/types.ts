
export interface Observation {
  id: number
  resourceId: number
  createdAt: string
  hasChanges: boolean
  previousSnapshot: string
  currentSnapshot: string
  diff: string
}

export interface ObservationPagination {
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export interface ObservationResponse {
  items: Observation[]
  pagination: ObservationPagination
}
