import { useEffect, useRef } from 'react'
import { Button } from '@/ui/Button'
import { formatTime, groupStepsByChapter } from './protocolApi'
import type { ProtocolScriptInfo } from './types'

type ChaptersDrawerProps = {
  script: ProtocolScriptInfo
  stepIndex: number
  onSeekStep: (index: number) => void
  onClose: () => void
}

const focusRing = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action'

export function ChaptersDrawer({ script, stepIndex, onSeekStep, onClose }: ChaptersDrawerProps) {
  const activeStepRef = useRef<HTMLButtonElement>(null)
  const groups = groupStepsByChapter(script)

  useEffect(() => {
    activeStepRef.current?.scrollIntoView({ block: 'nearest' })
  }, [stepIndex])

  return (
    <section
      aria-label="Protocol chapters and steps"
      className="absolute inset-x-0 bottom-full z-20 flex max-h-72 flex-col border-t border-line bg-ground shadow-lg"
    >
      <div className="flex items-center justify-between gap-2 border-b border-line px-4 py-2">
        <div className="flex min-w-0 items-center gap-2 text-xs">
          <strong className="truncate text-sm font-semibold">{script.name}</strong>
          {script.labware && (
            <span className="shrink-0 rounded border border-line bg-surface px-1.5 py-0.5 font-mono text-[11px] text-muted">
              {script.labware}
            </span>
          )}
          <span className="shrink-0 font-mono tabular-nums text-muted">
            {script.chapters.length} {script.chapters.length === 1 ? 'chapter' : 'chapters'} ·{' '}
            {script.steps.length} {script.steps.length === 1 ? 'step' : 'steps'}
          </span>
        </div>
        <Button
          className="h-7 px-2 text-xs"
          aria-label="Close chapters drawer"
          onClick={onClose}
        >
          Close
        </Button>
      </div>

      <div className="overflow-y-auto px-3 py-2">
        {groups.map((group) => (
          <div
            key={group.chapter ? `ch-${group.chapter.index}` : 'ungrouped'}
            className="mb-2 last:mb-0"
          >
            {group.chapter && (
              <button
                type="button"
                onClick={() => onSeekStep(group.chapter!.firstStepIndex)}
                className={`mb-1 flex w-full cursor-pointer items-center justify-between gap-2 rounded-md px-2 py-1 text-left text-xs font-semibold hover:bg-surface ${focusRing}`}
              >
                <span className="truncate">{group.chapter.name}</span>
                <span className="shrink-0 font-mono font-normal tabular-nums text-muted">
                  {formatTime(group.chapter.offsetMs)}
                </span>
              </button>
            )}

            <div className="flex flex-col gap-0.5 pl-2">
              {group.steps.map((step) => {
                const isActive = step.index === stepIndex
                return (
                  <button
                    key={step.index}
                    ref={isActive ? activeStepRef : undefined}
                    type="button"
                    aria-current={isActive ? 'step' : undefined}
                    onClick={() => onSeekStep(step.index)}
                    className={`flex w-full cursor-pointer items-baseline gap-2 rounded-md border px-2 py-1 text-left text-xs ${
                      isActive
                        ? 'border-action bg-surface'
                        : 'border-transparent hover:bg-surface/60'
                    } ${focusRing}`}
                  >
                    <span className="w-10 shrink-0 font-mono tabular-nums text-muted">
                      {formatTime(step.offsetMs)}
                    </span>
                    <span className="shrink-0 font-medium">{step.task}</span>
                    {step.summary && (
                      <span className="min-w-0 flex-1 truncate text-muted">{step.summary}</span>
                    )}
                    <span className="shrink-0 font-mono text-[11px] tabular-nums text-muted">
                      #{step.index}
                    </span>
                  </button>
                )
              })}
            </div>
          </div>
        ))}
      </div>
    </section>
  )
}
