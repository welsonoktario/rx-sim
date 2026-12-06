import type { Part } from '@/machine/types'
import { AspiratorBlockShape, AspiratorColumnShape, DispenserChipShape } from './NozzleShapes'
import { MicroplateShape } from './MicroplateShape'
import { BoxShape } from './BoxShape'
import { CylinderShape } from './CylinderShape'
import { ModelShape } from './ModelShape'

type PartShapeProps = {
  part: Part
  highlight?: boolean
  activeGlow?: string | null
  colorOverride?: string | null
  ghost?: boolean
}

export function PartShape({ part, highlight, activeGlow, colorOverride, ghost }: PartShapeProps) {
  if (part.id === 'plate-stage.plate') {
    return <MicroplateShape highlight={highlight} />
  }
  if (part.id === 'liquid-handler.aspirator-block') {
    return <AspiratorBlockShape highlight={highlight} />
  }
  if (part.id === 'liquid-handler.aspirator-head-z') {
    return <AspiratorColumnShape highlight={highlight} activeGlow={activeGlow} />
  }
  if (part.id.startsWith('liquid-handler.dispenser-head-z')) {
    return <DispenserChipShape partId={part.id} highlight={highlight} />
  }

  const box = part.visual?.box
  const cylinder = part.visual?.cylinder
  const model = part.visual?.model

  if (box) {
    return (
      <BoxShape
        part={part}
        size={box}
        highlight={highlight}
        activeGlow={activeGlow}
        colorOverride={colorOverride}
        ghost={ghost}
      />
    )
  }
  if (cylinder) {
    return (
      <CylinderShape
        part={part}
        size={cylinder}
        highlight={highlight}
        activeGlow={activeGlow}
        colorOverride={colorOverride}
      />
    )
  }
  if (model) return <ModelShape url={model} />
  return null
}
