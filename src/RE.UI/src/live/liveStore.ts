import { throttle } from 'es-toolkit'
import { create } from 'zustand'
import { matchPlatePreset, type PlatePresetId } from './platePresets'
import type { AxisState, DeviceState, ProtocolStatus } from './types'

const defaultDevices: DeviceState = {
  led: { color: 'Off', rainbow: false },
  gripperClosed: false,
  lidHeld: false,
  stirrerActive: false,
  stirrerVelocity: 0,
  openValves: [],
  cleanSource: null,
  pumps: {},
}

const defaultProtocol: ProtocolStatus = {
  state: 'idle',
  name: null,
  labware: null,
  elapsedMs: 0,
  durationMs: 0,
  speed: 1,
  stepIndex: 0,
  totalSteps: 0,
  currentTask: null,
  currentSummary: null,
}

type LiveState = {
  connected: boolean
  error: string | null
  positions: Record<string, number>
  axes: AxisState[]
  devices: DeviceState
  protocol: ProtocolStatus
  plateId: PlatePresetId
  lastProtocolLabware: string | null
  showEnclosure: boolean
  picked: string | null
  pick: (device: string | null) => void
  setPlateId: (plateId: PlatePresetId) => void
  toggleEnclosure: () => void
  applySnapshot: (axes: AxisState[]) => void
  applyDevices: (devices: DeviceState) => void
  applyProtocol: (protocol: ProtocolStatus) => void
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
    devices: defaultDevices,
    protocol: defaultProtocol,
    plateId: '1-well',
    lastProtocolLabware: null,
    showEnclosure: true,
    picked: null,
    pick: (picked) => set({ picked }),
    setPlateId: (plateId) => set({ plateId }),
    toggleEnclosure: () => set((state) => ({ showEnclosure: !state.showEnclosure })),
    applySnapshot(axes) {
      const moved = Object.fromEntries(axes.map((axis) => [axis.device, axis.position]))
      set((state) => ({ positions: { ...state.positions, ...moved } }))
      publishAxes(axes)
    },
    applyDevices: (devices) => set({ devices }),
    applyProtocol: (protocol) =>
      set((state) => {
        if (protocol.labware && protocol.labware !== state.lastProtocolLabware) {
          const matched = matchPlatePreset(protocol.labware)
          return {
            protocol,
            lastProtocolLabware: protocol.labware,
            plateId: matched ?? state.plateId,
          }
        }
        return { protocol }
      }),
    setConnected: (connected) => set({ connected }),
    setError: (error) => set({ error }),
    commandStarted: () => set({ error: null }),
  }
})
