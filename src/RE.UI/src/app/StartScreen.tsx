import { Mark } from '@/ui/Mark'

type StartScreenProps = { hostMissing: boolean }

export function StartScreen({ hostMissing }: StartScreenProps) {
  return (
    <div className="grid h-full place-items-center">
      <div className="flex flex-col items-center gap-4 text-lg">
        <Mark />
        {hostMissing ? <StartHostHint /> : <LoadingBar />}
      </div>
    </div>
  )
}

function LoadingBar() {
  return (
    <>
      <p>Loading...</p>
      <div className="h-0.5 w-40 overflow-hidden bg-surface">
        <div className="h-full w-1/3 bg-action motion-safe:animate-sweep" />
      </div>
    </>
  )
}

function StartHostHint() {
  return (
    <>
      <p>Start RE.Host</p>
      <p className="text-sm text-muted">rx-sim connects by itself once it runs</p>
      <code className="rounded-lg bg-surface px-3 py-2 font-mono text-sm">dotnet run --project src/RE.Host</code>
    </>
  )
}
