import type { Part } from '@/machine/types'
import { defaultColor } from './defaultColor'
import { highlightColor } from './highlightColor'

type CylinderShapeProps = { part: Part; size: [number, number]; highlight?: boolean }

export function CylinderShape({ part, size, highlight = false }: CylinderShapeProps) {
  const [diameter, height] = size

  return (
    <mesh rotation={[Math.PI / 2, 0, 0]}>
      <cylinderGeometry args={[diameter / 2, diameter / 2, height]} />
      <meshStandardMaterial
        color={part.visual?.color ?? defaultColor}
        emissive={highlightColor}
        emissiveIntensity={highlight ? 0.5 : 0}
      />
    </mesh>
  )
}
