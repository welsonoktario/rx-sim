import type { Part, Vector3 } from '@/machine/types'
import { defaultColor } from './defaultColor'
import { highlightColor } from './highlightColor'

type BoxShapeProps = {
  part: Part
  size: Vector3
  highlight?: boolean
  activeGlow?: string | null
  colorOverride?: string | null
  ghost?: boolean
}

export function BoxShape({
  part,
  size,
  highlight = false,
  activeGlow = null,
  colorOverride = null,
  ghost = false,
}: BoxShapeProps) {
  const isFrame = part.parent === null
  const translucent = isFrame || ghost
  const opacity = isFrame ? 0.1 : ghost ? 0.18 : 1
  const emissive = highlight ? highlightColor : (activeGlow ?? highlightColor)
  const emissiveIntensity = highlight ? 0.5 : activeGlow ? 0.45 : 0

  return (
    <mesh>
      <boxGeometry args={size} />
      <meshStandardMaterial
        emissive={emissive}
        emissiveIntensity={emissiveIntensity}
        color={colorOverride ?? part.visual?.color ?? defaultColor}
        transparent={translucent}
        opacity={opacity}
        depthWrite={!translucent}
      />
    </mesh>
  )
}
