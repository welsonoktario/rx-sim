export type Vector3 = [number, number, number]

export type Homing = {
  velocity: number
  acceleration: number
}

export type Axis = {
  device: string
  type: 'slide' | 'rotate'
  direction: Vector3
  scale?: number
  min: number
  max: number
  velocity: number
  acceleration: number
  jerk: number
  homing: Homing | null
}

export type Visual = {
  box?: Vector3 | null
  cylinder?: [number, number] | null
  color?: string | null
  model?: string | null
}

export type Part = {
  id: string
  parent: string | null
  at: Vector3
  tilt?: Vector3 | null
  visual?: Visual | null
  source: string
  axis?: Axis | null
}

export type Machine = {
  dispensers: number
  parts: Part[]
}
