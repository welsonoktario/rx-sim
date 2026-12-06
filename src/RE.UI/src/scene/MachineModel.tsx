import { useRef } from 'react'
import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { MathUtils, type Group } from 'three'
import { useLiveStore } from '@/live/liveStore'
import type { Part, Vector3 } from '@/machine/types'
import { DevicePartShape, PartDeviceOverlay } from './DeviceVisuals'
import { machineToThree } from './machineFrame'

type MachineModelProps = { parts: Part[] }

export function MachineModel({ parts }: MachineModelProps) {
  const roots = parts.filter((part) => part.parent === null)

  return (
    <group matrixAutoUpdate={false} matrix={machineToThree}>
      {roots.map((part) => (
        <PartNode key={part.id} part={part} parts={parts} parentDevice={null} />
      ))}
    </group>
  )
}

function tiltToRadians(tilt: Vector3 | null | undefined): Vector3 {
  const [x, y, z] = tilt ?? [0, 0, 0]
  return [MathUtils.degToRad(x), MathUtils.degToRad(y), MathUtils.degToRad(z)]
}

const dragPixels = 4

type PartNodeProps = { part: Part; parts: Part[]; parentDevice: string | null }

function PartNode({ part, parts, parentDevice }: PartNodeProps) {
  const groupRef = useRef<Group>(null)
  const children = parts.filter((child) => child.parent === part.id)
  const axis = part.axis
  const device = axis?.device ?? parentDevice
  const highlight = useLiveStore((state) => device !== null && state.picked === device)
  const baseRotation = tiltToRadians(part.tilt)

  useFrame((_, delta) => {
    const group = groupRef.current
    if (!group) return

    if (axis?.type === 'slide') {
      const value = useLiveStore.getState().positions[axis.device] ?? 0
      const [x, y, z] = part.at
      const [dx, dy, dz] = axis.direction
      group.position.set(x + dx * value, y + dy * value, z + dz * value)
    } else if (axis?.type === 'rotate') {
      const value = useLiveStore.getState().positions[axis.device] ?? 0
      const [rx, ry, rz] = baseRotation
      const [dx, dy, dz] = axis.direction
      const angle = MathUtils.degToRad(value * (axis.scale ?? 1))
      group.rotation.set(rx + dx * angle, ry + dy * angle, rz + dz * angle)
    }

    if (part.id === 'trough-station.stirrer') {
      const { stirrerActive, stirrerVelocity } = useLiveStore.getState().devices
      if (stirrerActive) {
        group.rotation.z += delta * Math.max(2, stirrerVelocity * 0.05)
      }
    }
  })

  function handleClick(event: ThreeEvent<MouseEvent>) {
    if (device === null || event.delta > dragPixels) return
    event.stopPropagation()
    useLiveStore.getState().pick(device)
  }

  function handlePointerOver() {
    if (device !== null) document.body.style.cursor = 'pointer'
  }

  function handlePointerOut() {
    if (device !== null) document.body.style.cursor = 'auto'
  }

  return (
    <group
      ref={groupRef}
      position={part.at}
      rotation={baseRotation}
      onClick={handleClick}
      onPointerOver={handlePointerOver}
      onPointerOut={handlePointerOut}
    >
      <DevicePartShape part={part} highlight={highlight} />
      <PartDeviceOverlay partId={part.id} />
      {children.map((child) => (
        <PartNode key={child.id} part={child} parts={parts} parentDevice={device} />
      ))}
    </group>
  )
}
