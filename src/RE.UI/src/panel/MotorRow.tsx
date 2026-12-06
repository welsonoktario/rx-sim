import { useEffect, useRef, useState, type SubmitEvent } from 'react'
import { home, move, stop } from '@/live/connection'
import { useLiveStore } from '@/live/liveStore'
import type { AxisState } from '@/live/types'
import type { Axis } from '@/machine/types'
import { Button } from '@/ui/Button'
import { shortName } from './deviceName'

type MotorRowProps = { axis: Axis }

const focusRing = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action'

export function MotorRow({ axis }: MotorRowProps) {
  const state = useLiveStore((live) => live.axes.find((item) => item.device === axis.device))
  const connected = useLiveStore((live) => live.connected)
  const picked = useLiveStore((live) => live.picked === axis.device)
  const pick = useLiveStore((live) => live.pick)
  const [target, setTarget] = useState('0')
  const rowRef = useRef<HTMLElement>(null)

  useEffect(() => {
    if (picked) rowRef.current?.scrollIntoView({ block: 'nearest' })
  }, [picked])

  function go(event: SubmitEvent) {
    event.preventDefault()
    if (target.trim() === '') return
    void move(axis.device, Number(target))
  }

  const stateWord = describeState(state, axis)
  const canHome = axis.homing !== null && axis.homing !== undefined

  return (
    <section
      ref={rowRef}
      className={`mt-1 rounded-lg border p-2 ${picked ? 'border-action bg-surface' : 'border-transparent'}`}
    >
      <div className="flex items-center gap-2">
        <button
          type="button"
          aria-expanded={picked}
          title={axis.device}
          onClick={() => pick(axis.device)}
          className={`grid min-h-8 flex-1 cursor-pointer grid-cols-[1fr_auto_auto] items-center gap-3 rounded-lg text-left text-sm ${focusRing}`}
        >
          <strong>{shortName(axis.device)}</strong>
          <span className="flex items-center gap-1.5">
            <StateDot word={stateWord} />
            {stateWord}
          </span>
          <span className={`w-24 text-right font-mono tabular-nums ${connected ? '' : 'opacity-50'}`}>
            {state ? formatPosition(axis, state.position) : '-'}
          </span>
        </button>
        <Button
          variant="danger"
          disabled={!connected}
          aria-label={`Stop ${axis.device}`}
          onClick={() => void stop(axis.device)}
        >
          Stop
        </Button>
      </div>
      <Track axis={axis} position={state?.position} />
      <p className="mt-1 text-xs text-muted">last command from: {state?.lastFrom ?? 'none'}</p>
      {picked && (
        <div className="mt-2 flex flex-col gap-2">
          <input
            type="range"
            className="w-full accent-action disabled:opacity-50"
            aria-label={`${axis.device} slider`}
            min={axis.min}
            max={axis.max}
            step="0.1"
            disabled={!connected}
            value={target}
            onChange={(event) => setTarget(event.target.value)}
          />
          <form className="flex items-center gap-2" onSubmit={go}>
            <input
              type="number"
              className={`h-8 w-24 rounded-lg border border-line bg-ground px-2 font-mono disabled:opacity-50 ${focusRing}`}
              aria-label={`${axis.device} target position`}
              disabled={!connected}
              value={target}
              onChange={(event) => setTarget(event.target.value)}
            />
            <Button type="submit" variant="primary" disabled={!connected}>
              Go
            </Button>
            {canHome && (
              <Button disabled={!connected} aria-label={`Home ${axis.device}`} onClick={() => void home(axis.device)}>
                Home
              </Button>
            )}
          </form>
        </div>
      )}
    </section>
  )
}

function formatPosition(axis: Axis, position: number) {
  if (axis.type === 'rotate') return `${(position * (axis.scale ?? 1)).toFixed(1)} °`
  return `${position.toFixed(2)} mm`
}

type TrackProps = { axis: Axis; position: number | undefined }

function Track({ axis, position }: TrackProps) {
  const fraction = position === undefined ? 0 : (position - axis.min) / (axis.max - axis.min)
  const percent = Math.min(100, Math.max(0, fraction * 100))

  return (
    <div className="relative mt-1 h-0.5 bg-line" aria-hidden="true">
      <span
        className="absolute top-1/2 size-2 -translate-x-1/2 -translate-y-1/2 rounded-full bg-ink"
        style={{ left: `${percent}%` }}
      />
    </div>
  )
}

const dotClass: Record<string, string> = {
  moving: 'bg-action motion-safe:animate-pulse',
  homing: 'border-2 border-action',
  homed: 'bg-ready',
  ready: 'bg-ready',
  'not homed': 'border-2 border-muted',
  unknown: 'border-2 border-muted',
}

function StateDot({ word }: { word: string }) {
  return <span className={`size-2 rounded-full ${dotClass[word]}`} aria-hidden="true" />
}

function describeState(state: AxisState | undefined, axis: Axis) {
  if (!state) return 'unknown'
  if (state.homing) return 'homing'
  if (state.moving) return 'moving'
  if (axis.homing === null || axis.homing === undefined) return 'ready'
  return state.homed ? 'homed' : 'not homed'
}
