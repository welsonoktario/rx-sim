export type AxisState = {
  device: string
  position: number
  moving: boolean
  homing: boolean
  homed: boolean
  lastFrom: 'panel' | 're-control' | 'replay' | null
}

export type PumpState = {
  active: boolean
  target: number
  direction?: string | null
  dose?: number | null
}

export type LedState = {
  color: string
  rainbow: boolean
}

export type DeviceState = {
  led: LedState
  gripperClosed: boolean
  lidHeld: boolean
  stirrerActive: boolean
  stirrerVelocity: number
  openValves: string[]
  cleanSource: string | null
  pumps: Record<string, PumpState>
}

export type ProtocolPlaybackState = 'idle' | 'paused' | 'playing' | 'completed'

export type ProtocolStatus = {
  state: ProtocolPlaybackState
  name: string | null
  labware: string | null
  elapsedMs: number
  durationMs: number
  speed: number
  stepIndex: number
  totalSteps: number
  currentTask: string | null
  currentSummary: string | null
}

export type Status = { connected: boolean; error: string | null }
