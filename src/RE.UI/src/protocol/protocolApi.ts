import type { ProtocolStatus } from '@/live/types'
import type { ProtocolChapter, ProtocolScriptInfo, ProtocolStepSummary } from './types'

export function formatTime(ms: number): string {
  if (!Number.isFinite(ms) || ms <= 0) return '00:00'
  const totalSeconds = Math.floor(ms / 1000)
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
}

export function findPreviousChapter(
  chapters: ProtocolChapter[],
  stepIndex: number,
): ProtocolChapter | null {
  for (let i = chapters.length - 1; i >= 0; i -= 1) {
    if (chapters[i].firstStepIndex < stepIndex) return chapters[i]
  }
  return null
}

export function findNextChapter(
  chapters: ProtocolChapter[],
  stepIndex: number,
): ProtocolChapter | null {
  for (const chapter of chapters) {
    if (chapter.firstStepIndex > stepIndex) return chapter
  }
  return null
}

export type ChapterGroup = {
  chapter: ProtocolChapter | null
  steps: ProtocolStepSummary[]
}

export function groupStepsByChapter(script: ProtocolScriptInfo): ChapterGroup[] {
  if (script.chapters.length === 0) {
    return script.steps.length > 0 ? [{ chapter: null, steps: script.steps }] : []
  }

  const sortedChapters = [...script.chapters].sort((a, b) => a.firstStepIndex - b.firstStepIndex)
  const groups: ChapterGroup[] = []

  const firstStart = sortedChapters[0].firstStepIndex
  const leadingSteps = script.steps.filter((step) => step.index < firstStart)
  if (leadingSteps.length > 0) {
    groups.push({ chapter: null, steps: leadingSteps })
  }

  for (let i = 0; i < sortedChapters.length; i += 1) {
    const chapter = sortedChapters[i]
    const nextStart = i + 1 < sortedChapters.length ? sortedChapters[i + 1].firstStepIndex : Infinity
    const steps = script.steps.filter(
      (step) => step.index >= chapter.firstStepIndex && step.index < nextStart,
    )
    groups.push({ chapter, steps })
  }

  return groups
}

export type UploadPayload =
  | { kind: 'timeline'; body: { timeline: unknown; autoPlay?: boolean } }
  | { kind: 'log'; body: { name: string; content: string; autoPlay?: boolean } }

export function buildUploadPayload(filename: string, content: string): UploadPayload {
  const isJson = filename.toLowerCase().endsWith('.json') || content.trimStart().startsWith('{')
  if (!isJson) {
    return { kind: 'log', body: { name: filename, content } }
  }

  let parsed: unknown
  try {
    parsed = JSON.parse(content)
  } catch (error) {
    const message = error instanceof Error ? error.message : String(error)
    throw new Error(`Invalid JSON in ${filename}: ${message}`)
  }

  if (parsed !== null && typeof parsed === 'object' && 'timeline' in parsed) {
    return { kind: 'timeline', body: parsed as { timeline: unknown; autoPlay?: boolean } }
  }

  return { kind: 'timeline', body: { timeline: parsed } }
}

async function readErrorMessage(response: Response): Promise<string> {
  const text = (await response.text()).trim()
  if (!text) return `HTTP ${response.status}`
  try {
    const data = JSON.parse(text) as Record<string, unknown>
    for (const key of ['error', 'detail', 'message', 'title']) {
      if (typeof data[key] === 'string' && data[key].trim() !== '') return data[key]
    }
  } catch {
    // Plain-text error body
  }
  return text
}

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, init)
  if (!response.ok) throw new Error(await readErrorMessage(response))
  return (await response.json()) as T
}

function postJson<T>(url: string, body?: unknown): Promise<T> {
  return requestJson<T>(url, {
    method: 'POST',
    headers: body !== undefined ? { 'Content-Type': 'application/json' } : undefined,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  })
}

export function fetchSamples(): Promise<string[]> {
  return requestJson<string[]>('/api/protocol/samples')
}

export async function fetchScript(): Promise<ProtocolScriptInfo | null> {
  const response = await fetch('/api/protocol/script')
  if (response.status === 204) return null
  if (!response.ok) throw new Error(await readErrorMessage(response))
  return (await response.json()) as ProtocolScriptInfo
}

export function loadSample(name: string): Promise<ProtocolScriptInfo> {
  return postJson<ProtocolScriptInfo>(`/api/protocol/samples/${encodeURIComponent(name)}`)
}

export function loadProtocol(body: {
  name?: string
  content: string
  autoPlay?: boolean
}): Promise<ProtocolScriptInfo> {
  return postJson<ProtocolScriptInfo>('/api/protocol/load', body)
}

export function loadProtocolTimeline(body: {
  timeline: unknown
  autoPlay?: boolean
}): Promise<ProtocolScriptInfo> {
  return postJson<ProtocolScriptInfo>('/api/protocol/load-timeline', body)
}

export async function uploadProtocolFile(file: File): Promise<ProtocolScriptInfo> {
  const content = await file.text()
  const payload = buildUploadPayload(file.name, content)
  return payload.kind === 'timeline'
    ? loadProtocolTimeline(payload.body)
    : loadProtocol(payload.body)
}

export function playProtocol(): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/play')
}

export function pauseProtocol(): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/pause')
}

export function stopProtocol(): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/stop')
}

export function stepNext(): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/step/next')
}

export function stepBack(): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/step/back')
}

export function seekTime(elapsedMs: number): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/seek', { elapsedMs })
}

export function seekStep(stepIndex: number): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/seek', { stepIndex })
}

export function setSpeed(speed: number): Promise<ProtocolStatus> {
  return postJson<ProtocolStatus>('/api/protocol/speed', { speed })
}
