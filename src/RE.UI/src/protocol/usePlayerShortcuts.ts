import { useEffect } from 'react'
import { useLiveStore } from '@/live/liveStore'
import { runProtocolAction } from './protocolActions'
import {
  findNextChapter,
  findPreviousChapter,
  pauseProtocol,
  playProtocol,
  seekStep,
  stepBack,
  stepNext,
} from './protocolApi'
import type { ProtocolChapter } from './types'

function isEditableTarget(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) return false
  const tag = target.tagName
  if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return true
  return target.isContentEditable
}

export function usePlayerShortcuts(chapters: ProtocolChapter[]) {
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.metaKey || event.ctrlKey || event.altKey) return
      if (isEditableTarget(event.target)) return

      const protocol = useLiveStore.getState().protocol
      const hasScript = protocol.totalSteps > 0 || protocol.name !== null
      if (!hasScript) return

      if (event.code === 'Space' || event.key === ' ') {
        if (event.shiftKey) return
        event.preventDefault()
        void runProtocolAction(protocol.state === 'playing' ? pauseProtocol : playProtocol)
        return
      }

      if (event.key === 'ArrowLeft') {
        event.preventDefault()
        if (event.shiftKey) {
          const prev = findPreviousChapter(chapters, protocol.stepIndex)
          if (prev) void runProtocolAction(() => seekStep(prev.firstStepIndex))
        } else if (protocol.stepIndex > 0) {
          void runProtocolAction(stepBack)
        }
        return
      }

      if (event.key === 'ArrowRight') {
        event.preventDefault()
        if (event.shiftKey) {
          const next = findNextChapter(chapters, protocol.stepIndex)
          if (next) void runProtocolAction(() => seekStep(next.firstStepIndex))
        } else if (protocol.stepIndex < protocol.totalSteps) {
          void runProtocolAction(stepNext)
        }
      }
    }

    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [chapters])
}
