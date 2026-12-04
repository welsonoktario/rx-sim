import { homeAll, stopAll } from '@/live/connection'
import { useLiveStore } from '@/live/liveStore'
import { Button } from '@/ui/Button'
import { Mark } from '@/ui/Mark'

export function TopBar() {
  const connected = useLiveStore((state) => state.connected)

  return (
    <header className="flex h-12 items-center justify-between border-b border-line bg-ground px-4">
      <div className="flex items-center gap-4">
        <Mark />
        <span className="flex items-center gap-2 text-sm">
          <span className={`size-2 rounded-full ${connected ? 'bg-ready' : 'bg-muted'}`} />
          {connected ? 'connected' : 'not connected'}
        </span>
      </div>
      <div className="flex items-center gap-2">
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
