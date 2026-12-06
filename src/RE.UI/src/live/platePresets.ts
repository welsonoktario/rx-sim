export type PlatePresetId =
  | '1-well'
  | '4-well'
  | '6-well'
  | '6-well-square'
  | '8-well'
  | '96-well'
  | '96-transwell'
  | '384-well'

export type PlatePreset = {
  id: PlatePresetId
  label: string
  kind: 'rect-wells' | 'circle-wells' | 'transwell' | 'square-grid'
  width: number
  length: number
  height: number
  liddedHeight: number
  rows: number
  cols: number
  rowOffset: number
  colOffset: number
  rowPitch: number
  colPitch: number
  wellRowSize: number
  wellColSize: number
  wellDepth: number
  /** Only for HTS Transwell: receiver basal access ports & receiver depth. */
  basal?: {
    rowOffset: number
    colOffset: number
    portDiameter: number
    receiverDiameter: number
    receiverDepth: number
    receiverHeight: number
  }
  source: string
}

export const platePresets: PlatePreset[] = [
  {
    id: '1-well',
    label: '1-Well Rect',
    kind: 'rect-wells',
    width: 85.48,
    length: 127.76,
    height: 14.4,
    liddedHeight: 16.5,
    rows: 1,
    cols: 1,
    rowOffset: 42.74,
    colOffset: 63.88,
    rowPitch: 0,
    colPitch: 0,
    wellRowSize: 70.0,
    wellColSize: 121.0,
    wellDepth: 11.8,
    source: 're-control Greiner Microplate 1 Well Rectangular (01K1FNBHJC2JGZD8XN4J4AP002.json)',
  },
  {
    id: '4-well',
    label: '4-Well Rect',
    kind: 'rect-wells',
    width: 85.48,
    length: 127.76,
    height: 14.5,
    liddedHeight: 16.6,
    rows: 1,
    cols: 4,
    rowOffset: 42.74,
    colOffset: 17.65,
    rowPitch: 0,
    colPitch: 30.7,
    wellRowSize: 79.4,
    wellColSize: 29.3,
    wellDepth: 11.6,
    source: 're-control ThermoFisher Microplate 4 Well Rectangular (01K1FNFJ6KSW5ZQVB4PJ4AZ006.json)',
  },
  {
    id: '6-well',
    label: '6-Well Round',
    kind: 'circle-wells',
    width: 85.48,
    length: 127.76,
    height: 19.0,
    liddedHeight: 20.0,
    rows: 2,
    cols: 3,
    rowOffset: 23.24,
    colOffset: 24.88,
    rowPitch: 39.0,
    colPitch: 39.0,
    wellRowSize: 35.58,
    wellColSize: 35.58,
    wellDepth: 16.5,
    source: 're-control Greiner Microplate 6 Well Plate Circular (01KBPN174CWCQ95P35NHWNA018.json)',
  },
  {
    id: '6-well-square',
    label: '6-Well Square',
    kind: 'rect-wells',
    width: 85.48,
    length: 127.76,
    height: 19.0,
    liddedHeight: 20.0,
    rows: 2,
    cols: 3,
    rowOffset: 24.74,
    colOffset: 27.88,
    rowPitch: 36.0,
    colPitch: 36.0,
    wellRowSize: 35.0,
    wellColSize: 35.0,
    wellDepth: 16.5,
    source: 're-control Formulatrix Microplate 6 Well Square (01KBPYNDBBWWFD2KKN6E5SQ020.json)',
  },
  {
    id: '8-well',
    label: '8-Well Rect',
    kind: 'rect-wells',
    width: 85.48,
    length: 127.76,
    height: 14.5,
    liddedHeight: 16.6,
    rows: 2,
    cols: 4,
    rowOffset: 22.49,
    colOffset: 17.65,
    rowPitch: 40.5,
    colPitch: 30.7,
    wellRowSize: 37.6,
    wellColSize: 29.3,
    wellDepth: 11.6,
    source: 're-control ThermoFisher Microplate 8 Well Rectangular (01K1FNGAWGA56WCEZ9J9DD6007.json)',
  },
  {
    id: '96-well',
    label: '96-Well Round',
    kind: 'circle-wells',
    width: 85.48,
    length: 127.76,
    height: 14.4,
    liddedHeight: 16.5,
    rows: 8,
    cols: 12,
    rowOffset: 11.24,
    colOffset: 14.38,
    rowPitch: 9.0,
    colPitch: 9.0,
    wellRowSize: 6.58,
    wellColSize: 6.58,
    wellDepth: 10.9,
    source: 're-control Brand Microplate 96 Well Circular (01K1FNCB0BBKEYJMR8YN8TZ003.json)',
  },
  {
    id: '96-transwell',
    label: '96 HTS Transwell',
    kind: 'transwell',
    width: 85.471,
    length: 127.762,
    height: 17.4,
    liddedHeight: 19.51,
    rows: 8,
    cols: 12,
    rowOffset: 11.237,
    colOffset: 14.381,
    rowPitch: 9.0,
    colPitch: 9.0,
    wellRowSize: 4.267,
    wellColSize: 4.267,
    wellDepth: 13.0,
    basal: {
      rowOffset: 8.02,
      colOffset: 17.7,
      portDiameter: 3.2,
      receiverDiameter: 7.0,
      receiverDepth: 14.68,
      receiverHeight: 14.8,
    },
    source: 're-control HTS Transwell Microplate 96 Well (01K1FNJF8QHNKD42XGPK7NE010.json)',
  },
  {
    id: '384-well',
    label: '384-Well Square',
    kind: 'square-grid',
    width: 85.48,
    length: 127.76,
    height: 14.4,
    liddedHeight: 16.5,
    rows: 16,
    cols: 24,
    rowOffset: 8.99,
    colOffset: 12.13,
    rowPitch: 4.5,
    colPitch: 4.5,
    wellRowSize: 3.7,
    wellColSize: 3.7,
    wellDepth: 11.5,
    source: 're-control Greiner/Corning Microplate 384 Well Square (01K7ZRVQZ4QV4EHRN36BWTQ017.json)',
  },
]

const presetById = new Map<PlatePresetId, PlatePreset>(platePresets.map((p) => [p.id, p]))

export function getPlatePreset(id: PlatePresetId): PlatePreset {
  return presetById.get(id) ?? platePresets[0]
}

export function matchPlatePreset(labwareName: string | null | undefined): PlatePresetId | null {
  if (!labwareName) return null
  const lower = labwareName.toLowerCase()
  if (lower.includes('transwell')) return '96-transwell'
  if (lower.includes('384')) return '384-well'
  if (lower.includes('96')) return '96-well'
  if (lower.includes('8 well') || lower.includes('8-well')) return '8-well'
  if (lower.includes('6 well') || lower.includes('6-well')) {
    return lower.includes('square') ? '6-well-square' : '6-well'
  }
  if (lower.includes('4 well') || lower.includes('4-well')) return '4-well'
  if (lower.includes('1 well') || lower.includes('1-well')) return '1-well'
  return null
}

/**
 * Convert plate row/col index to local (x, y) coordinates centered on the plate footprint.
 * Matches re-control RobotCoordinateTransformerV2 & plate.ref.json:
 * - Row 0 (A) is toward +X (back edge), increasing rows go toward -X (front).
 * - Col 0 (1) is toward +Y (right edge, closer to LH head), increasing cols go toward -Y (left)
 *   so moving PlateStageY in +Y brings higher columns under the fixed LH nozzles.
 */
export function wellCenter(preset: PlatePreset, row: number, col: number): [number, number] {
  const x = preset.width / 2 - (preset.rowOffset + row * preset.rowPitch)
  const y = preset.length / 2 - (preset.colOffset + col * preset.colPitch)
  return [x, y]
}

export function basalPortCenter(preset: PlatePreset, row: number, col: number): [number, number] {
  const basal = preset.basal!
  const x = preset.width / 2 - (basal.rowOffset + row * preset.rowPitch)
  const y = preset.length / 2 - (basal.colOffset + col * preset.colPitch)
  return [x, y]
}
