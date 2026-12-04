import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import type { AxisState } from './types'

function axis(device: string, position: number): AxisState {
  return { device, position, moving: false, homing: false, homed: true, lastFrom: null }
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
