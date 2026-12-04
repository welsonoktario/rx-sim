import { useRef } from 'react'
import { useFrame, type ThreeEvent } from '@react-three/fiber'
import { MathUtils, type Group } from 'three'
import { useLiveStore } from '@/live/liveStore'
import type { Part, Vector3 } from '@/machine/types'
import { machineToThree } from './machineFrame'
import { PartShape } from './shapes/PartShape'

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

  useFrame(() => {
    if (!axis || !groupRef.current) return
    const value = useLiveStore.getState().positions[axis.device] ?? 0
    const [x, y, z] = part.at
    const [dx, dy, dz] = axis.direction
    groupRef.current.position.set(x + dx * value, y + dy * value, z + dz * value)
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
      rotation={tiltToRadians(part.tilt)}
      onClick={handleClick}
      onPointerOver={handlePointerOver}
      onPointerOut={handlePointerOut}
    >
      <PartShape part={part} highlight={highlight} />
      {children.map((child) => (
        <PartNode key={child.id} part={child} parts={parts} parentDevice={device} />
      ))}
    </group>
  )
}
