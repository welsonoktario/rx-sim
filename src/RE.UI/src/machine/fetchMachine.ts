import type { Machine } from './types'

export async function fetchMachine(): Promise<Machine> {
  const response = await fetch('/api/machine')
  if (!response.ok) throw new Error(`HTTP ${response.status}`)
  return response.json()
}
