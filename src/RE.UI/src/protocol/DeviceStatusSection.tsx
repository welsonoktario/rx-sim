import { useLiveStore } from '@/live/liveStore'
import type { PumpState } from '@/live/types'
import { platePresets, type PlatePresetId } from '@/live/platePresets'
import { LedDot } from './LedDot'
import { isLedActive } from './ledColor'

function formatPumpLabel(name: string, pump: PumpState): string {
  if (pump.dose !== null && pump.dose !== undefined) return `${name} · ${pump.dose}`
  return `${name} · ${Math.round(pump.target)}%`
}

export function DeviceStatusSection() {
  const devices = useLiveStore((state) => state.devices)
  const plateId = useLiveStore((state) => state.plateId)
  const setPlateId = useLiveStore((state) => state.setPlateId)
  const showEnclosure = useLiveStore((state) => state.showEnclosure)
  const toggleEnclosure = useLiveStore((state) => state.toggleEnclosure)
  const activePumps = Object.entries(devices.pumps).filter(([, pump]) => pump.active)
  const ledLabel = devices.led.rainbow ? 'Rainbow' : devices.led.color || 'Off'
  const ledOn = isLedActive(devices.led.color, devices.led.rainbow)

  const activeCount =
    activePumps.length +
    devices.openValves.length +
    (devices.stirrerActive ? 1 : 0) +
    (devices.cleanSource ? 1 : 0)

  return (
    <details open className="mb-3 border-b border-line pb-3">
      <summary className="flex cursor-pointer items-center justify-between py-1 text-sm font-semibold">
        Devices
        <span className="font-normal text-muted">
          {activeCount > 0 ? `${activeCount} active` : 'idle'}
        </span>
      </summary>

      <div className="mt-1.5 grid grid-cols-2 gap-1.5 text-xs">
        <div className="rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <div className="text-[11px] text-muted">LED</div>
          <div className="mt-0.5 flex items-center gap-1.5 font-medium">
            <LedDot led={devices.led} />
            <span className={ledOn ? '' : 'text-muted'}>{ledLabel}</span>
          </div>
        </div>

        <div className="rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <div className="text-[11px] text-muted">Stirrer</div>
          <div className="mt-0.5 font-mono tabular-nums">
            {devices.stirrerActive ? (
              <span className="font-medium text-ink">Spinning ({devices.stirrerVelocity})</span>
            ) : (
              <span className="text-muted">Off</span>
            )}
          </div>
        </div>

        <div className="col-span-2 flex items-center justify-between gap-2 rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <label htmlFor="plate-preset-select" className="text-[11px] text-muted">
            Labware Plate
          </label>
          <select
            id="plate-preset-select"
            aria-label="Labware plate shape"
            value={plateId}
            onChange={(event) => setPlateId(event.target.value as PlatePresetId)}
            className="h-6 rounded border border-line bg-ground px-1.5 text-xs font-medium text-ink focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action"
          >
            {platePresets.map((preset) => (
              <option key={preset.id} value={preset.id}>
                {preset.label}
              </option>
            ))}
          </select>
        </div>

        <div className="col-span-2 flex items-center justify-between gap-2 rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <span className="text-[11px] text-muted">Enclosure</span>
          <button
            type="button"
            aria-pressed={showEnclosure}
            onClick={toggleEnclosure}
            className="h-6 cursor-pointer rounded border border-line bg-ground px-2 text-xs font-medium text-ink hover:bg-surface focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action"
          >
            {showEnclosure ? 'Visible' : 'Hidden'}
          </button>
        </div>

        <div className="col-span-2 flex items-center justify-between rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <span className="text-[11px] text-muted">Gripper / Lid</span>
          <span className="font-medium">
            {devices.gripperClosed ? 'Closed' : 'Open'} ·{' '}
            {devices.lidHeld ? 'Lid held' : 'Lid on plate'}
          </span>
        </div>

        <div className="col-span-2 rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <div className="text-[11px] text-muted">Active Pumps</div>
          <div className="mt-1 flex flex-wrap gap-1">
            {activePumps.length > 0 ? (
              activePumps.map(([name, pump]) => (
                <span
                  key={name}
                  className="rounded border border-action/40 bg-action/10 px-1.5 py-0.5 font-mono text-[11px] font-medium tabular-nums"
                >
                  {formatPumpLabel(name, pump)}
                </span>
              ))
            ) : (
              <span className="text-muted">All idle</span>
            )}
          </div>
        </div>

        <div className="col-span-2 rounded-lg border border-line bg-surface/50 px-2.5 py-1.5">
          <div className="text-[11px] text-muted">Open Valves</div>
          <div className="mt-1 flex flex-wrap gap-1">
            {devices.openValves.length > 0 || devices.cleanSource ? (
              <>
                {devices.openValves.map((valve) => (
                  <span
                    key={valve}
                    className="rounded border border-ready/40 bg-ready/10 px-1.5 py-0.5 font-mono text-[11px] font-medium"
                  >
                    {valve}
                  </span>
                ))}
                {devices.cleanSource && (
                  <span className="rounded border border-line bg-ground px-1.5 py-0.5 font-mono text-[11px] font-medium">
                    Clean: {devices.cleanSource}
                  </span>
                )}
              </>
            ) : (
              <span className="text-muted">All closed</span>
            )}
          </div>
        </div>
      </div>
    </details>
  )
}
