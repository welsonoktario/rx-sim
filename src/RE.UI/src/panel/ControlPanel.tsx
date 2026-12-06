import { groupBy } from 'es-toolkit'
import { useLiveStore } from '@/live/liveStore'
import type { Axis, Part } from '@/machine/types'
import { DeviceStatusSection } from '@/protocol/DeviceStatusSection'
import { groupLabel } from './deviceName'
import { MotorRow } from './MotorRow'

type ControlPanelProps = { parts: Part[] }

export function ControlPanel({ parts }: ControlPanelProps) {
  const error = useLiveStore((state) => state.error)
  const motors = parts.flatMap((part) => (part.axis ? [part.axis] : []))
  const groups = Object.entries(groupBy(motors, (axis) => groupLabel(axis.device)))

  return (
    <aside
      className="box-border w-95 overflow-y-auto border-l border-line bg-ground p-3"
      aria-label="Control panel"
    >
      {error && (
        <div className="mb-3 rounded-lg border border-danger p-2 text-sm font-medium" role="alert">
          {error}
        </div>
      )}
      <DeviceStatusSection />
      {groups.map(([label, axes]) => (
        <MotorGroup key={label} label={label} axes={axes} />
      ))}
    </aside>
  )
}

type MotorGroupProps = { label: string; axes: Axis[] }

function MotorGroup({ label, axes }: MotorGroupProps) {
  return (
    <details open className="mb-3">
      <summary className="flex cursor-pointer items-center justify-between py-1 text-sm font-semibold">
        {label}
        <span className="font-normal text-muted">
          {axes.length} {axes.length === 1 ? 'motor' : 'motors'}
        </span>
      </summary>
      {axes.map((axis) => (
        <MotorRow key={axis.device} axis={axis} />
      ))}
    </details>
  )
}
