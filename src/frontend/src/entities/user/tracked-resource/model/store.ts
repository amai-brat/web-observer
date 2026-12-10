
import { create } from 'zustand'
import { persist, createJSONStorage } from 'zustand/middleware'

export type Schedule = 'day' | 'week' | 'month'

export interface TrackedResource {
  id: number
  template: string
  name: string
  url: string
  schedule: Schedule
  cron: string
  lastCheck: string
  lastChanged: string
}

interface TrackedResourceState {
  resources: TrackedResource[]
  addResource: (resource: TrackedResource) => void
  deleteResource: (id: number) => void
  updateSchedule: (id: number, schedule: Schedule, cron: string) => void
}

export const useTrackedResourceStore =
  create<TrackedResourceState>()(
    persist(
      (set) => ({
        resources: [],

        addResource: (resource) =>
          set((state) => ({
            resources: [...state.resources, resource],
          })),

        deleteResource: (id) =>
          set((state) => ({
            resources: state.resources.filter(
              (resource) => resource.id !== id,
            ),
          })),

        updateSchedule: (id, schedule, cron) =>
          set((state) => ({
            resources: state.resources.map((resource) =>
              resource.id === id
                ? { ...resource, schedule, cron }
                : resource,
            ),
          })),
      }),
      {
        name: 'webobserver-tracked-resources',
        storage: createJSONStorage(() => localStorage),
      },
    ),
  )
