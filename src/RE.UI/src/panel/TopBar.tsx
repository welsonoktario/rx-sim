import { homeAll, stopAll } from '@/live/connection'
import { useLiveStore } from '@/live/liveStore'
import { LedDot } from '@/protocol/LedDot'
import { isLedActive } from '@/protocol/ledColor'
import { Button } from '@/ui/Button'
import { Mark } from '@/ui/Mark'

export function TopBar() {
  const connected = useLiveStore((state) => state.connected)
  const led = useLiveStore((state) => state.devices.led)
  const showEnclosure = useLiveStore((state) => state.showEnclosure)
  const toggleEnclosure = useLiveStore((state) => state.toggleEnclosure)
  const showLed = isLedActive(led.color, led.rainbow)

  return (
    <header className="flex h-12 items-center justify-between border-b border-line bg-ground px-4">
      <div className="flex items-center gap-4">
        <Mark />
        <span className="flex items-center gap-2 text-sm">
          <span className={`size-2 rounded-full ${connected ? 'bg-ready' : 'bg-muted'}`} />
          {connected ? 'connected' : 'not connected'}
        </span>
        {showLed && (
          <span
            className="flex items-center gap-1.5 rounded-full border border-line bg-surface/60 px-2.5 py-0.5 text-xs font-medium"
            aria-label={`LED ${led.rainbow ? 'Rainbow' : led.color}`}
          >
            <LedDot led={led} />
            <span>{led.rainbow ? 'Rainbow' : led.color}</span>
          </span>
        )}
      </div>
      <div className="flex items-center gap-2">
        <Button aria-pressed={!showEnclosure} onClick={toggleEnclosure}>
          {showEnclosure ? 'Hide enclosure' : 'Show enclosure'}
        </Button>
        <Button disabled={!connected} onClick={() => void homeAll()}>
          Home all
        </Button>
        <Button variant="danger" disabled={!connected} onClick={() => void stopAll()}>
          Stop all <kbd className="ml-1 font-mono text-xs text-muted">Esc</kbd>
        </Button>
      </div>
    </header>
  )
}
