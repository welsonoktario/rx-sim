import { useMachine } from '@/machine/useMachine'
import { Viewport } from '@/scene/Viewport'
import { ControlPanel } from '@/panel/ControlPanel'
import { TopBar } from '@/panel/TopBar'
import { StartScreen } from './StartScreen'
import { useStopOnEscape } from './useStopOnEscape'

export function App() {
  const { data: machine, failureCount } = useMachine()
  useStopOnEscape()

  if (machine === undefined) return <StartScreen hostMissing={failureCount > 0} />

  return (
    <div className="flex h-full flex-col">
      <TopBar />
      <div className="flex min-h-0 flex-1">
        <div className="flex-1">
          <Viewport parts={machine.parts} />
        </div>
        <ControlPanel parts={machine.parts} />
      </div>
    </div>
  )
}
