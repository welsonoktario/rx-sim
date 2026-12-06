import { useRef, useState, type ChangeEvent, type KeyboardEvent, type PointerEvent } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { throttle } from 'es-toolkit'
import { useLiveStore } from '@/live/liveStore'
import { Button } from '@/ui/Button'
import { ChaptersDrawer } from './ChaptersDrawer'
import { runProtocolAction } from './protocolActions'
import {
  fetchSamples,
  fetchScript,
  formatTime,
  loadSample,
  pauseProtocol,
  playProtocol,
  seekStep,
  seekTime,
  setSpeed,
  stepBack,
  stepNext,
  stopProtocol,
  uploadProtocolFile,
} from './protocolApi'
import type { ProtocolScriptInfo } from './types'
import { usePlayerShortcuts } from './usePlayerShortcuts'

const speedOptions = [0.25, 0.5, 1, 2, 4, 8]
const focusRing = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action'
const selectClass =
  `h-8 cursor-pointer rounded-lg border border-line bg-ground px-2 text-xs text-ink ` +
  `hover:bg-surface disabled:cursor-not-allowed disabled:opacity-50 ${focusRing}`

const throttledSeekTime = throttle(
  (ms: number) => {
    void runProtocolAction(() => seekTime(ms))
  },
  80,
  { edges: ['leading', 'trailing'] },
)

export function PlayerBar() {
  const protocol = useLiveStore((state) => state.protocol)
  const queryClient = useQueryClient()
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [scrubMs, setScrubMs] = useState<number | null>(null)
  const [loading, setLoading] = useState(false)
  const trackRef = useRef<HTMLDivElement>(null)
  const fileInputRef = useRef<HTMLInputElement>(null)
  const draggingRef = useRef(false)

  const { data: samples = [] } = useQuery({
    queryKey: ['protocol', 'samples'],
    queryFn: fetchSamples,
    staleTime: 60_000,
  })

  const { data: script = null } = useQuery({
    queryKey: ['protocol', 'script', protocol.name, protocol.totalSteps],
    queryFn: fetchScript,
  })

  const chapters = script?.chapters ?? []
  usePlayerShortcuts(chapters)

  const durationMs = protocol.durationMs || script?.durationMs || 0
  const totalSteps = protocol.totalSteps || script?.steps.length || 0
  const hasScript = script !== null || totalSteps > 0 || protocol.name !== null
  const isPlaying = protocol.state === 'playing'
  const displayMs = scrubMs ?? protocol.elapsedMs
  const progressPct = durationMs > 0 ? Math.min(100, Math.max(0, (displayMs / durationMs) * 100)) : 0
  const canOpenDrawer = script !== null && (script.chapters.length > 0 || script.steps.length > 0)

  function msFromClientX(clientX: number): number {
    const track = trackRef.current
    if (!track || durationMs <= 0) return 0
    const rect = track.getBoundingClientRect()
    if (rect.width <= 0) return 0
    const ratio = Math.min(1, Math.max(0, (clientX - rect.left) / rect.width))
    return Math.round(ratio * durationMs)
  }

  function handlePointerDown(event: PointerEvent<HTMLDivElement>) {
    if (!hasScript || durationMs <= 0) return
    event.currentTarget.setPointerCapture(event.pointerId)
    draggingRef.current = true
    const ms = msFromClientX(event.clientX)
    setScrubMs(ms)
    throttledSeekTime(ms)
  }

  function handlePointerMove(event: PointerEvent<HTMLDivElement>) {
    if (!draggingRef.current) return
    const ms = msFromClientX(event.clientX)
    setScrubMs(ms)
    throttledSeekTime(ms)
  }

  async function finishScrub(clientX: number) {
    if (!draggingRef.current) return
    draggingRef.current = false
    throttledSeekTime.cancel()
    const finalMs = msFromClientX(clientX)
    setScrubMs(finalMs)
    await runProtocolAction(() => seekTime(finalMs))
    if (!draggingRef.current) setScrubMs(null)
  }

  function handleSliderKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (!hasScript || durationMs <= 0) return
    if (event.key === 'Home') {
      event.preventDefault()
      void runProtocolAction(() => seekTime(0))
    } else if (event.key === 'End') {
      event.preventDefault()
      void runProtocolAction(() => seekTime(durationMs))
    }
  }

  function syncLoadedScript(info: ProtocolScriptInfo) {
    queryClient.setQueryData(['protocol', 'script', info.name, info.steps.length], info)
    void queryClient.invalidateQueries({ queryKey: ['protocol', 'script'] })
  }

  async function handleSampleChange(event: ChangeEvent<HTMLSelectElement>) {
    const sampleName = event.target.value
    if (!sampleName) return
    setLoading(true)
    useLiveStore.getState().commandStarted()
    try {
      const info = await loadSample(sampleName)
      syncLoadedScript(info)
    } catch (error) {
      useLiveStore.getState().setError(error instanceof Error ? error.message : String(error))
    } finally {
      setLoading(false)
    }
  }

  async function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    setLoading(true)
    useLiveStore.getState().commandStarted()
    try {
      const info = await uploadProtocolFile(file)
      syncLoadedScript(info)
    } catch (error) {
      useLiveStore.getState().setError(error instanceof Error ? error.message : String(error))
    } finally {
      setLoading(false)
    }
  }

  const selectedSample = protocol.name && samples.includes(protocol.name) ? protocol.name : ''
  const captionText = [protocol.currentTask, protocol.currentSummary].filter(Boolean).join(' · ')

  return (
    <div className="relative shrink-0 border-t border-line bg-ground px-4 py-2.5">
      {drawerOpen && canOpenDrawer && script && (
        <ChaptersDrawer
          script={script}
          stepIndex={protocol.stepIndex}
          onSeekStep={(index) => void runProtocolAction(() => seekStep(index))}
          onClose={() => setDrawerOpen(false)}
        />
      )}

      {/* Row 1: Interactive Scrubber Timeline */}
      <div
        ref={trackRef}
        role="slider"
        tabIndex={hasScript ? 0 : -1}
        aria-label="Protocol timeline"
        aria-valuemin={0}
        aria-valuemax={durationMs}
        aria-valuenow={Math.round(displayMs)}
        aria-valuetext={`${formatTime(displayMs)} of ${formatTime(durationMs)}`}
        aria-disabled={!hasScript}
        onPointerDown={handlePointerDown}
        onPointerMove={handlePointerMove}
        onPointerUp={(event) => void finishScrub(event.clientX)}
        onPointerCancel={(event) => void finishScrub(event.clientX)}
        onKeyDown={handleSliderKeyDown}
        className={`group relative flex h-5 w-full touch-none items-center rounded ${
          hasScript ? 'cursor-pointer' : 'cursor-not-allowed opacity-50'
        } ${focusRing}`}
      >
        <div className="relative h-1.5 w-full rounded-full bg-surface">
          <div
            className="h-full rounded-full bg-action"
            style={{ width: `${progressPct}%` }}
          />

          {durationMs > 0 &&
            chapters.map((chapter) => {
              const pct = Math.min(100, Math.max(0, (chapter.offsetMs / durationMs) * 100))
              return (
                <button
                  key={chapter.index}
                  type="button"
                  title={`${chapter.name} (${formatTime(chapter.offsetMs)})`}
                  aria-label={`Jump to chapter ${chapter.name} (${formatTime(chapter.offsetMs)})`}
                  onPointerDown={(event) => event.stopPropagation()}
                  onClick={(event) => {
                    event.stopPropagation()
                    void runProtocolAction(() => seekStep(chapter.firstStepIndex))
                  }}
                  style={{ left: `${pct}%` }}
                  className={`absolute top-1/2 z-10 flex h-4 w-2 -translate-x-1/2 -translate-y-1/2 cursor-pointer items-center justify-center rounded-xs ${focusRing}`}
                >
                  <span className="h-2.5 w-0.5 rounded-full bg-ink/45 transition-colors hover:bg-ink" />
                </button>
              )
            })}

          {hasScript && (
            <span
              aria-hidden="true"
              style={{ left: `${progressPct}%` }}
              className="pointer-events-none absolute top-1/2 z-20 size-3 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-ground bg-action shadow-xs transition-transform group-hover:scale-115"
            />
          )}
        </div>
      </div>

      {/* Row 2: Transport Controls */}
      <div className="mt-1.5 flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-1.5">
          <Button
            className="px-2"
            aria-label="Previous step"
            title="Previous step (←), Shift+← previous chapter"
            disabled={!hasScript || protocol.stepIndex <= 0}
            onClick={() => void runProtocolAction(stepBack)}
          >
            ⏮
          </Button>
          <Button
            variant="primary"
            className="min-w-9 px-2.5"
            aria-label={isPlaying ? 'Pause' : 'Play'}
            title="Play / Pause (Space)"
            disabled={!hasScript}
            onClick={() => void runProtocolAction(isPlaying ? pauseProtocol : playProtocol)}
          >
            {isPlaying ? '⏸' : '▶'}
          </Button>
          <Button
            className="px-2"
            aria-label="Next step"
            title="Next step (→), Shift+→ next chapter"
            disabled={!hasScript || protocol.stepIndex >= totalSteps}
            onClick={() => void runProtocolAction(stepNext)}
          >
            ⏭
          </Button>
          <Button
            className="px-2"
            aria-label="Stop and restart"
            title="Stop & reset to 00:00"
            disabled={!hasScript}
            onClick={() => void runProtocolAction(stopProtocol)}
          >
            ⏹
          </Button>

          <span className="ml-1.5 font-mono text-xs tabular-nums text-muted">
            {formatTime(displayMs)} / {formatTime(durationMs)}
          </span>
          <span className="font-mono text-xs tabular-nums text-muted">
            Step {protocol.stepIndex}/{totalSteps}
          </span>
        </div>

        <div className="flex min-w-0 flex-1 items-center justify-center gap-2">
          <Button
            className="px-2.5 text-xs"
            aria-expanded={drawerOpen && canOpenDrawer}
            disabled={!canOpenDrawer}
            onClick={() => setDrawerOpen((open) => !open)}
          >
            Chapters{chapters.length > 0 ? ` (${chapters.length})` : ''}
          </Button>
          {captionText && (
            <span className="hidden min-w-0 truncate text-xs text-muted xl:inline" title={captionText}>
              {captionText}
            </span>
          )}
        </div>

        <div className="flex items-center gap-1.5">
          <select
            aria-label="Playback speed"
            className={`${selectClass} font-mono tabular-nums`}
            value={speedOptions.includes(protocol.speed) ? protocol.speed : 1}
            disabled={!hasScript}
            onChange={(event) => void runProtocolAction(() => setSpeed(Number(event.target.value)))}
          >
            {speedOptions.map((option) => (
              <option key={option} value={option}>
                {option}×
              </option>
            ))}
          </select>

          <select
            aria-label="Load sample protocol"
            className={`${selectClass} max-w-44`}
            value={selectedSample}
            disabled={loading || samples.length === 0}
            onChange={(event) => void handleSampleChange(event)}
          >
            <option value="">{samples.length === 0 ? 'No samples' : 'Samples…'}</option>
            {samples.map((name) => (
              <option key={name} value={name}>
                {name}
              </option>
            ))}
          </select>

          <Button
            className="px-2.5 text-xs"
            disabled={loading}
            onClick={() => fileInputRef.current?.click()}
          >
            Upload
          </Button>
          <input
            ref={fileInputRef}
            type="file"
            accept=".log,.txt,.json"
            className="hidden"
            aria-label="Upload protocol log or timeline JSON"
            onChange={(event) => void handleFileChange(event)}
          />
        </div>
      </div>
    </div>
  )
}
