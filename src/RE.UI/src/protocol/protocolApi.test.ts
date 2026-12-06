import { afterEach, describe, expect, test, vi } from 'vitest'
import { isLedActive, resolveLedHex } from './ledColor'
import {
  buildUploadPayload,
  fetchScript,
  findNextChapter,
  findPreviousChapter,
  formatTime,
  groupStepsByChapter,
  loadSample,
} from './protocolApi'
import type { ProtocolChapter, ProtocolScriptInfo } from './types'

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('formatTime', () => {
  test('formats milliseconds as mm:ss', () => {
    expect(formatTime(0)).toBe('00:00')
    expect(formatTime(999)).toBe('00:00')
    expect(formatTime(5_000)).toBe('00:05')
    expect(formatTime(65_400)).toBe('01:05')
    expect(formatTime(3_661_000)).toBe('61:01')
  })

  test('clamps negative and non-finite inputs to 00:00', () => {
    expect(formatTime(-1000)).toBe('00:00')
    expect(formatTime(Number.NaN)).toBe('00:00')
    expect(formatTime(Number.POSITIVE_INFINITY)).toBe('00:00')
  })
})

describe('chapter navigation', () => {
  const chapters: ProtocolChapter[] = [
    { index: 0, name: 'Init', offsetMs: 0, firstStepIndex: 0 },
    { index: 1, name: 'Wash', offsetMs: 10_000, firstStepIndex: 5 },
    { index: 2, name: 'Finish', offsetMs: 30_000, firstStepIndex: 12 },
  ]

  test('findPreviousChapter jumps to chapter start or previous chapter', () => {
    expect(findPreviousChapter(chapters, 0)).toBeNull()
    expect(findPreviousChapter(chapters, 3)?.firstStepIndex).toBe(0)
    expect(findPreviousChapter(chapters, 5)?.firstStepIndex).toBe(0)
    expect(findPreviousChapter(chapters, 8)?.firstStepIndex).toBe(5)
    expect(findPreviousChapter(chapters, 15)?.firstStepIndex).toBe(12)
  })

  test('findNextChapter jumps to first chapter strictly after stepIndex', () => {
    expect(findNextChapter(chapters, 0)?.firstStepIndex).toBe(5)
    expect(findNextChapter(chapters, 4)?.firstStepIndex).toBe(5)
    expect(findNextChapter(chapters, 5)?.firstStepIndex).toBe(12)
    expect(findNextChapter(chapters, 12)).toBeNull()
  })
})

describe('groupStepsByChapter', () => {
  test('groups steps under chapters in order', () => {
    const script: ProtocolScriptInfo = {
      name: 'Demo',
      labware: '96-well',
      durationMs: 20_000,
      chapters: [
        { index: 0, name: 'Prep', offsetMs: 0, firstStepIndex: 0 },
        { index: 1, name: 'Run', offsetMs: 5_000, firstStepIndex: 2 },
      ],
      steps: [
        { index: 0, offsetMs: 0, task: 'Home', summary: 'Home all' },
        { index: 1, offsetMs: 2_000, task: 'Delid', summary: 'Remove lid' },
        { index: 2, offsetMs: 5_000, task: 'Dispense', summary: 'Fill wells' },
      ],
    }

    const groups = groupStepsByChapter(script)
    expect(groups).toHaveLength(2)
    expect(groups[0].chapter?.name).toBe('Prep')
    expect(groups[0].steps.map((s) => s.index)).toEqual([0, 1])
    expect(groups[1].chapter?.name).toBe('Run')
    expect(groups[1].steps.map((s) => s.index)).toEqual([2])
  })

  test('handles scripts with no chapters', () => {
    const script: ProtocolScriptInfo = {
      name: 'Flat',
      labware: '96-well',
      durationMs: 1_000,
      chapters: [],
      steps: [{ index: 0, offsetMs: 0, task: 'Home', summary: 'Home all' }],
    }

    const groups = groupStepsByChapter(script)
    expect(groups).toHaveLength(1)
    expect(groups[0].chapter).toBeNull()
    expect(groups[0].steps).toHaveLength(1)
  })
})

describe('buildUploadPayload', () => {
  test('wraps raw JSON object into timeline payload', () => {
    const payload = buildUploadPayload('run.json', '{"steps": [1, 2]}')
    expect(payload).toEqual({
      kind: 'timeline',
      body: { timeline: { steps: [1, 2] } },
    })
  })

  test('preserves already-wrapped timeline JSON payload', () => {
    const payload = buildUploadPayload('wrapped.json', '{"timeline": {"name": "A"}, "autoPlay": true}')
    expect(payload).toEqual({
      kind: 'timeline',
      body: { timeline: { name: 'A' }, autoPlay: true },
    })
  })

  test('detects JSON content even without .json extension', () => {
    const payload = buildUploadPayload('export.txt', '  {"name": "Inline"}')
    expect(payload).toEqual({
      kind: 'timeline',
      body: { timeline: { name: 'Inline' } },
    })
  })

  test('treats non-JSON text as protocol log upload', () => {
    const payload = buildUploadPayload('sample.log', '2026-01-01 INFO Start')
    expect(payload).toEqual({
      kind: 'log',
      body: { name: 'sample.log', content: '2026-01-01 INFO Start' },
    })
  })

  test('throws on malformed JSON upload', () => {
    expect(() => buildUploadPayload('bad.json', '{not valid')).toThrow(/Invalid JSON in bad\.json/)
  })
})

describe('ledColor helpers', () => {
  test('resolves known LED colors case-insensitively and checks active state', () => {
    expect(resolveLedHex('Lime')).toBe('#4ade80')
    expect(resolveLedHex('Off')).toBeNull()
    expect(isLedActive('Off', false)).toBe(false)
    expect(isLedActive('Off', true)).toBe(true)
    expect(isLedActive('Blue', false)).toBe(true)
  })
})

describe('protocol HTTP helpers', () => {
  test('fetchScript returns null on 204 NoContent', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 204 })))
    await expect(fetchScript()).resolves.toBeNull()
  })

  test('loadSample URL-encodes name and surfaces server error messages', async () => {
    const fetchMock = vi.fn(
      async () =>
        new Response(JSON.stringify({ error: 'Sample not found' }), {
          status: 400,
          headers: { 'Content-Type': 'application/json' },
        }),
    )
    vi.stubGlobal('fetch', fetchMock)

    await expect(loadSample('my sample.log')).rejects.toThrow('Sample not found')
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/protocol/samples/my%20sample.log',
      expect.objectContaining({ method: 'POST' }),
    )
  })
})
