import type { Part, Vector3 } from '@/machine/types'
import { defaultColor } from './defaultColor'
import { highlightColor } from './highlightColor'

type BoxShapeProps = { part: Part; size: Vector3; highlight?: boolean }

export function BoxShape({ part, size, highlight = false }: BoxShapeProps) {
  const isFrame = part.parent === null

  return (
    <mesh>
      <boxGeometry args={size} />
      <meshStandardMaterial
        emissive={highlightColor}
        emissiveIntensity={highlight ? 0.5 : 0}
        color={part.visual?.color ?? defaultColor}
        transparent={isFrame}
        opacity={isFrame ? 0.1 : 1}
        depthWrite={!isFrame}
      />
    </mesh>
  )
}
