import { useLiveStore } from '@/live/liveStore'
import type { ProtocolStatus } from '@/live/types'

export async function runProtocolAction(
  action: () => Promise<ProtocolStatus>,
): Promise<ProtocolStatus | null> {
  const store = useLiveStore.getState()
  store.commandStarted()
  try {
    const status = await action()
    useLiveStore.getState().applyProtocol(status)
    return status
  } catch (error) {
    useLiveStore.getState().setError(error instanceof Error ? error.message : String(error))
    return null
  }
}
