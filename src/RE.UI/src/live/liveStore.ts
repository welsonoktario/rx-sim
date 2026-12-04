import { throttle } from 'es-toolkit'
import { create } from 'zustand'
import type { AxisState } from './types'

type LiveState = {
  connected: boolean
  error: string | null
  positions: Record<string, number>
  axes: AxisState[]
  picked: string | null
  pick: (device: string | null) => void
  applySnapshot: (axes: AxisState[]) => void
  setConnected: (value: boolean) => void
  setError: (message: string) => void
  commandStarted: () => void
}

const axesIntervalMs = 100

function readPoseFromUrl() {
  const pose = new URLSearchParams(globalThis.location?.search).get('pose')
  const result: Record<string, number> = {}
  for (const entry of pose?.split(',') ?? []) {
    const [device, value] = entry.split(':')
    if (device && Number.isFinite(Number(value))) result[device] = Number(value)
  }
  return result
}

export const useLiveStore = create<LiveState>()((set) => {
  const publishAxes = throttle((axes: AxisState[]) => set({ axes }), axesIntervalMs, {
    edges: ['leading', 'trailing'],
  })

  return {
    connected: false,
    error: null,
    positions: readPoseFromUrl(),
    axes: [],
    picked: null,
    pick: (picked) => set({ picked }),
    applySnapshot(axes) {
      const moved = Object.fromEntries(axes.map((axis) => [axis.device, axis.position]))
      set((state) => ({ positions: { ...state.positions, ...moved } }))
      publishAxes(axes)
    },
    setConnected: (connected) => set({ connected }),
    setError: (error) => set({ error }),
    commandStarted: () => set({ error: null }),
  }
})
