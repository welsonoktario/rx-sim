export type AxisState = {
  device: string
  position: number
  moving: boolean
  homing: boolean
  homed: boolean
  lastFrom: 'panel' | 're-control' | null
}

export type Status = { connected: boolean; error: string | null }
