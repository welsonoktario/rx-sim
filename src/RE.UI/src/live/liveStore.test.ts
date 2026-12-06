import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import type { AxisState, DeviceState, ProtocolStatus } from './types'

function axis(device: string, position: number, lastFrom: AxisState['lastFrom'] = null): AxisState {
  return { device, position, moving: false, homing: false, homed: true, lastFrom }
}

async function loadFreshStore() {
  vi.resetModules()
  const { useLiveStore } = await import('./liveStore')
  return useLiveStore
}

beforeEach(() => {
  vi.useFakeTimers()
})

afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

test('snapshot moves positions at once', async () => {
  const store = await loadFreshStore()

  store.getState().applySnapshot([axis('plate-stage.hand-y', 12.5)])

  expect(store.getState().positions['plate-stage.hand-y']).toBe(12.5)
})

test('panel axes update at most every 100 ms and end on the latest', async () => {
  const store = await loadFreshStore()
  const { applySnapshot } = store.getState()

  applySnapshot([axis('a', 1)])
  expect(store.getState().axes[0].position).toBe(1)

  vi.advanceTimersByTime(30)
  applySnapshot([axis('a', 2)])
  vi.advanceTimersByTime(30)
  applySnapshot([axis('a', 3)])
  expect(store.getState().axes[0].position).toBe(1)

  vi.advanceTimersByTime(100)
  expect(store.getState().axes[0].position).toBe(3)
})

test('pose values from the URL are the starting positions', async () => {
  vi.stubGlobal('location', { search: '?pose=plate-stage.hand-y:200' })

  const store = await loadFreshStore()

  expect(store.getState().positions['plate-stage.hand-y']).toBe(200)
})

test('error clears when the next command starts', async () => {
  const store = await loadFreshStore()

  store.getState().setError('x')
  expect(store.getState().error).toBe('x')

  store.getState().commandStarted()
  expect(store.getState().error).toBeNull()
})

test('applyDevices updates device state from sensible defaults', async () => {
  const store = await loadFreshStore()

  expect(store.getState().devices).toEqual({
    led: { color: 'Off', rainbow: false },
    gripperClosed: false,
    lidHeld: false,
    stirrerActive: false,
    stirrerVelocity: 0,
    openValves: [],
    cleanSource: null,
    pumps: {},
  })

  const next: DeviceState = {
    led: { color: 'Lime', rainbow: false },
    gripperClosed: true,
    lidHeld: true,
    stirrerActive: true,
    stirrerVelocity: 600,
    openValves: ['Waste'],
    cleanSource: 'Water',
    pumps: {
      Dispenser1: { active: true, target: 100, direction: 'dispense', dose: 25 },
      Aspirator: { active: false, target: 0 },
    },
  }

  store.getState().applyDevices(next)

  expect(store.getState().devices).toEqual(next)
})

test('applyProtocol updates protocol playback status from idle defaults', async () => {
  const store = await loadFreshStore()

  expect(store.getState().protocol).toEqual({
    state: 'idle',
    name: null,
    labware: null,
    elapsedMs: 0,
    durationMs: 0,
    speed: 1,
    stepIndex: 0,
    totalSteps: 0,
    currentTask: null,
    currentSummary: null,
  })

  const status: ProtocolStatus = {
    state: 'playing',
    name: 'Standard Wash',
    labware: '96-well',
    elapsedMs: 12500,
    durationMs: 60000,
    speed: 2,
    stepIndex: 4,
    totalSteps: 20,
    currentTask: 'Aspirate',
    currentSummary: 'Aspirating columns 1-12',
  }

  store.getState().applyProtocol(status)

  expect(store.getState().protocol).toEqual(status)
})

test('snapshot preserves replay lastFrom source', async () => {
  const store = await loadFreshStore()

  store.getState().applySnapshot([axis('plate-stage.hand-y', 142.5, 'replay')])

  expect(store.getState().axes[0].lastFrom).toBe('replay')
})

test('toggleEnclosure flips enclosure visibility from default true', async () => {
  const store = await loadFreshStore()

  expect(store.getState().showEnclosure).toBe(true)

  store.getState().toggleEnclosure()
  expect(store.getState().showEnclosure).toBe(false)

  store.getState().toggleEnclosure()
  expect(store.getState().showEnclosure).toBe(true)
})
