import type { Part } from '@/machine/types'
import { defaultColor } from './defaultColor'
import { highlightColor } from './highlightColor'

type CylinderShapeProps = {
  part: Part
  size: [number, number]
  highlight?: boolean
  activeGlow?: string | null
  colorOverride?: string | null
}

export function CylinderShape({
  part,
  size,
  highlight = false,
  activeGlow = null,
  colorOverride = null,
}: CylinderShapeProps) {
  const [diameter, height] = size
  const emissive = highlight ? highlightColor : (activeGlow ?? highlightColor)
  const emissiveIntensity = highlight ? 0.5 : activeGlow ? 0.45 : 0

  return (
    <mesh rotation={[Math.PI / 2, 0, 0]}>
      <cylinderGeometry args={[diameter / 2, diameter / 2, height]} />
      <meshStandardMaterial
        color={colorOverride ?? part.visual?.color ?? defaultColor}
        emissive={emissive}
        emissiveIntensity={emissiveIntensity}
      />
    </mesh>
  )
}
