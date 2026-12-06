import type { LedState } from '@/live/types'
import { resolveLedHex } from './ledColor'

type LedDotProps = {
  led: LedState
}

const rainbowBackground = 'conic-gradient(#ef4444, #eab308, #22c55e, #06b6d4, #2563eb, #a855f7, #ef4444)'

export function LedDot({ led }: LedDotProps) {
  if (led.rainbow) {
    return (
      <span
        aria-hidden="true"
        className="inline-block size-2.5 shrink-0 rounded-full motion-safe:animate-[spin_3s_linear_infinite]"
        style={{ background: rainbowBackground }}
      />
    )
  }

  const hex = resolveLedHex(led.color)
  if (!hex) {
    return <span aria-hidden="true" className="inline-block size-2.5 shrink-0 rounded-full bg-muted/50" />
  }

  return (
    <span
      aria-hidden="true"
      className="inline-block size-2.5 shrink-0 rounded-full ring-1 ring-ink/15"
      style={{ backgroundColor: hex }}
    />
  )
}
