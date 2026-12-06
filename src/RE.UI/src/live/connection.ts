import { HubConnectionBuilder } from '@microsoft/signalr'
import { useLiveStore } from './liveStore'
import type { AxisState, DeviceState, ProtocolStatus } from './types'

const retryDelayMs = 2000
const live = () => useLiveStore.getState()

const connection = new HubConnectionBuilder()
  .withUrl('/hub/sim')
  .withAutomaticReconnect()
  .build()

connection.on('Snapshot', (axes: AxisState[]) => live().applySnapshot(axes))
connection.on('Devices', (devices: DeviceState) => live().applyDevices(devices))
connection.on('Protocol', (protocol: ProtocolStatus) => live().applyProtocol(protocol))
connection.on('Error', (message) => live().setError(message))
connection.onreconnecting(() => live().setConnected(false))
connection.onreconnected(() => live().setConnected(true))
connection.onclose(() => {
  live().setConnected(false)
  void start()
})

async function start() {
  for (;;) {
    try {
      await connection.start()
      live().setConnected(true)
      return
    } catch {
      await new Promise((resolve) => setTimeout(resolve, retryDelayMs))
    }
  }
}

async function send(method: string, ...args: unknown[]) {
  live().commandStarted()
  try {
    await connection.invoke(method, ...args)
  } catch (error) {
    live().setError(error instanceof Error ? error.message : String(error))
  }
}

void start()
import.meta.hot?.dispose(() => void connection.stop())

export const move = (device: string, position: number) => send('Move', device, position)
export const home = (device: string) => send('Home', device)
export const stop = (device: string) => send('Stop', device)
export const homeAll = () => send('HomeAll')
export const stopAll = () => send('StopAll')
