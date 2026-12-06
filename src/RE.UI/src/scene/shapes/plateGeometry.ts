import { ExtrudeGeometry, Path, Shape } from 'three'
import { basalPortCenter, wellCenter, type PlatePreset, type PlatePresetId } from '@/live/platePresets'

const A1_CHAMFER = 4.0
const FLANGE_HEIGHT = 2.4
const FLANGE_OVERHANG = 1.0
const WALL_THICKNESS = 1.6

/**
 * ANSI/SBS rectangular footprint with chamfered A1 corner at (+width/2, -length/2).
 */
export function createSbsFootprint(width: number, length: number, chamfer = A1_CHAMFER): Shape {
  const hw = width / 2
  const hl = length / 2
  const shape = new Shape()
  shape.moveTo(-hw, -hl)
  shape.lineTo(hw - chamfer, -hl)
  shape.lineTo(hw, -hl + chamfer)
  shape.lineTo(hw, hl)
  shape.lineTo(-hw, hl)
  shape.closePath()
  return shape
}

function addRectHole(shape: Shape, cx: number, cy: number, sx: number, sy: number) {
  const hx = sx / 2
  const hy = sy / 2
  const hole = new Path()
  hole.moveTo(cx - hx, cy - hy)
  hole.lineTo(cx - hx, cy + hy)
  hole.lineTo(cx + hx, cy + hy)
  hole.lineTo(cx + hx, cy - hy)
  hole.closePath()
  shape.holes.push(hole)
}

function addCircleHole(shape: Shape, cx: number, cy: number, radius: number, segments = 14) {
  const hole = new Path()
  hole.absarc(cx, cy, radius, 0, Math.PI * 2, true)
  // absarc uses curveSegments on ExtrudeGeometry; keep clean circular path
  void segments
  shape.holes.push(hole)
}

export type PlateGeometries = {
  flange: ExtrudeGeometry
  skirtWalls: ExtrudeGeometry
  floor: ExtrudeGeometry
  topDeck: ExtrudeGeometry | null
  /** HTS Transwell upper insert tray deck (only when kind === 'transwell'). */
  transwellTray: ExtrudeGeometry | null
}

const plateGeoCache = new Map<PlatePresetId, PlateGeometries>()

export function getPlateGeometries(preset: PlatePreset): PlateGeometries {
  const cached = plateGeoCache.get(preset.id)
  if (cached) return cached

  const built = buildPlateGeometries(preset)
  plateGeoCache.set(preset.id, built)
  return built
}

function buildPlateGeometries(preset: PlatePreset): PlateGeometries {
  const bodyW = preset.width - FLANGE_OVERHANG * 2
  const bodyL = preset.length - FLANGE_OVERHANG * 2

  // 1. Base stepped SBS flange (z: 0 .. FLANGE_HEIGHT)
  const flangeShape = createSbsFootprint(preset.width, preset.length, A1_CHAMFER)
  const flange = new ExtrudeGeometry(flangeShape, {
    depth: FLANGE_HEIGHT,
    bevelEnabled: false,
    curveSegments: 12,
  })

  // 2. Floor slab sitting inside the flange
  const floorHeight = Math.max(1.2, (preset.basal?.receiverHeight ?? preset.height) - preset.wellDepth)
  const floorShape = createSbsFootprint(bodyW - 0.4, bodyL - 0.4, A1_CHAMFER - 0.5)
  const floor = new ExtrudeGeometry(floorShape, {
    depth: floorHeight,
    bevelEnabled: false,
    curveSegments: 12,
  })

  // 3. Outer skirt walls (hollow perimeter from flange to receiver/plate top)
  const outerHeight = (preset.basal?.receiverHeight ?? preset.height) - FLANGE_HEIGHT
  const skirtShape = createSbsFootprint(bodyW, bodyL, A1_CHAMFER - 0.4)
  addRectHole(skirtShape, 0, 0, bodyW - WALL_THICKNESS * 2, bodyL - WALL_THICKNESS * 2)
  const skirtWalls = new ExtrudeGeometry(skirtShape, {
    depth: outerHeight,
    bevelEnabled: false,
    curveSegments: 12,
  })

  // 4. Kind-specific top deck / cavity wall extrusion
  let topDeck: ExtrudeGeometry | null = null
  let transwellTray: ExtrudeGeometry | null = null

  if (preset.kind === 'rect-wells') {
    const deckShape = createSbsFootprint(bodyW, bodyL, A1_CHAMFER - 0.4)
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [cx, cy] = wellCenter(preset, r, c)
        addRectHole(deckShape, cx, cy, preset.wellRowSize, preset.wellColSize)
      }
    }
    topDeck = new ExtrudeGeometry(deckShape, {
      depth: preset.wellDepth,
      bevelEnabled: false,
      curveSegments: 8,
    })
  } else if (preset.kind === 'circle-wells') {
    const deckShape = createSbsFootprint(bodyW, bodyL, A1_CHAMFER - 0.4)
    const radius = preset.wellRowSize / 2
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [cx, cy] = wellCenter(preset, r, c)
        addCircleHole(deckShape, cx, cy, radius)
      }
    }
    topDeck = new ExtrudeGeometry(deckShape, {
      depth: 1.4,
      bevelEnabled: false,
      curveSegments: preset.wellRowSize > 20 ? 28 : 12,
    })
  } else if (preset.kind === 'transwell' && preset.basal) {
    // Receiver deck: 96 receiver cavities + 96 offset basal access ports merged visually
    const receiverDeck = createSbsFootprint(bodyW, bodyL, A1_CHAMFER - 0.4)
    const recvR = preset.basal.receiverDiameter / 2
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [cx, cy] = wellCenter(preset, r, c)
        addCircleHole(receiverDeck, cx, cy, recvR)
      }
    }
    topDeck = new ExtrudeGeometry(receiverDeck, {
      depth: 1.3,
      bevelEnabled: false,
      curveSegments: 12,
    })

    // Upper HTS Transwell insert tray deck with 96 apical openings + 96 offset basal pipette ports
    const trayDeck = createSbsFootprint(bodyW - 1.2, bodyL - 1.2, A1_CHAMFER - 0.6)
    const apicalR = preset.wellRowSize / 2
    const basalR = preset.basal.portDiameter / 2
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [ax, ay] = wellCenter(preset, r, c)
        addCircleHole(trayDeck, ax, ay, apicalR)
        const [bx, by] = basalPortCenter(preset, r, c)
        addCircleHole(trayDeck, bx, by, basalR)
      }
    }
    transwellTray = new ExtrudeGeometry(trayDeck, {
      depth: 2.2,
      bevelEnabled: false,
      curveSegments: 10,
    })
  } else if (preset.kind === 'square-grid') {
    // Perimeter collar deck around the 16x24 grid opening
    const gridW = (preset.rows - 1) * preset.rowPitch + preset.wellRowSize
    const gridL = (preset.cols - 1) * preset.colPitch + preset.wellColSize
    const [firstX, firstY] = wellCenter(preset, 0, 0)
    const [lastX, lastY] = wellCenter(preset, preset.rows - 1, preset.cols - 1)
    const centerX = (firstX + lastX) / 2
    const centerY = (firstY + lastY) / 2

    const collarShape = createSbsFootprint(bodyW, bodyL, A1_CHAMFER - 0.4)
    addRectHole(collarShape, centerX, centerY, gridW, gridL)
    topDeck = new ExtrudeGeometry(collarShape, {
      depth: preset.wellDepth,
      bevelEnabled: false,
      curveSegments: 8,
    })
  }

  return { flange, skirtWalls, floor, topDeck, transwellTray }
}

type LidGeometries = {
  top: ExtrudeGeometry
  skirt: ExtrudeGeometry
}

let cachedLid: LidGeometries | null = null

export function getLidGeometries(): LidGeometries {
  if (cachedLid) return cachedLid

  const lidW = 85.8
  const lidL = 128.1
  const skirtH = 5.5
  const topThickness = 1.4

  const topShape = createSbsFootprint(lidW, lidL, A1_CHAMFER)
  const top = new ExtrudeGeometry(topShape, {
    depth: topThickness,
    bevelEnabled: false,
    curveSegments: 10,
  })

  const skirtShape = createSbsFootprint(lidW, lidL, A1_CHAMFER)
  addRectHole(skirtShape, 0, 0, lidW - 2.6, lidL - 2.6)
  const skirt = new ExtrudeGeometry(skirtShape, {
    depth: skirtH,
    bevelEnabled: false,
    curveSegments: 10,
  })

  cachedLid = { top, skirt }
  return cachedLid
}
