import { useLiveStore } from '@/live/liveStore'
import { useMachine } from '@/machine/useMachine'
import { ControlPanel } from '@/panel/ControlPanel'
import { TopBar } from '@/panel/TopBar'
import { PlayerBar } from '@/protocol/PlayerBar'
import { Viewport } from '@/scene/Viewport'
import { StartScreen } from './StartScreen'
import { useStopOnEscape } from './useStopOnEscape'

export function App() {
  const { data: machine, failureCount } = useMachine()
  useStopOnEscape()

  if (machine === undefined) return <StartScreen hostMissing={failureCount > 0} />

  const embedded = new URLSearchParams(globalThis.location?.search).get('embed') === '1'

  return (
    <div className="flex h-full flex-col">
      {!embedded && <TopBar />}
      <div className="flex min-h-0 flex-1">
        <div className="flex min-h-0 flex-1 flex-col">
          <div className="relative min-h-0 flex-1">
            <Viewport parts={machine.parts} />
            <ProtocolCaption />
          </div>
          <PlayerBar />
        </div>
        <ControlPanel parts={machine.parts} />
      </div>
    </div>
  )
}

function ProtocolCaption() {
  const currentTask = useLiveStore((state) => state.protocol.currentTask)
  const currentSummary = useLiveStore((state) => state.protocol.currentSummary)

  if (!currentTask && !currentSummary) return null

  return (
    <div
      aria-live="polite"
      className="pointer-events-none absolute top-3 left-3 z-10 max-w-md rounded-lg border border-line bg-ground/90 px-3 py-1.5 backdrop-blur-xs"
    >
      {currentTask && <div className="text-xs font-semibold text-ink">{currentTask}</div>}
      {currentSummary && <div className="text-xs text-muted">{currentSummary}</div>}
    </div>
  )
}
