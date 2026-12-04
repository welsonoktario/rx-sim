import type { Part } from '@/machine/types'
import { BoxShape } from './BoxShape'
import { CylinderShape } from './CylinderShape'
import { ModelShape } from './ModelShape'

type PartShapeProps = { part: Part; highlight?: boolean }

export function PartShape({ part, highlight }: PartShapeProps) {
  const box = part.visual?.box
  const cylinder = part.visual?.cylinder
  const model = part.visual?.model

  if (box) return <BoxShape part={part} size={box} highlight={highlight} />
  if (cylinder) return <CylinderShape part={part} size={cylinder} highlight={highlight} />
  if (model) return <ModelShape url={model} />
  return null
}
