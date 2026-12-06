import { describe, expect, it } from 'vitest'
import {
  basalPortCenter,
  getPlatePreset,
  matchPlatePreset,
  platePresets,
  wellCenter,
} from '@/live/platePresets'
import { getLidGeometries, getPlateGeometries } from './plateGeometry'

describe('platePresets', () => {
  it('provides all supported microplate formats (1, 4, 6 round/square, 8, 96, 96 HTS Transwell, 384)', () => {
    expect(platePresets.map((p) => p.id)).toEqual([
      '1-well',
      '4-well',
      '6-well',
      '6-well-square',
      '8-well',
      '96-well',
      '96-transwell',
      '384-well',
    ])
  })

  it('matches re-control labware names to the right preset', () => {
    expect(matchPlatePreset('Greiner Microplate 1 Well Rectangular')).toBe('1-well')
    expect(matchPlatePreset('ThermoFisher Microplate 4 Well Rectangular')).toBe('4-well')
    expect(matchPlatePreset('Greiner Microplate 6 Well Plate Circular')).toBe('6-well')
    expect(matchPlatePreset('Formulatrix Microplate 6 Well Square')).toBe('6-well-square')
    expect(matchPlatePreset('ThermoFisher Microplate 8 Well Rectangular')).toBe('8-well')
    expect(matchPlatePreset('Brand Microplate 96 Well Circular')).toBe('96-well')
    expect(matchPlatePreset('HTS Transwell Microplate 96 Well')).toBe('96-transwell')
    expect(matchPlatePreset('Corning Microplate 384 Well Square (#3764)')).toBe('384-well')
    expect(matchPlatePreset(null)).toBeNull()
  })

  it('aligns 96-well A1 center with re-control RobotCoordinateTransformerV2 offsets', () => {
    const p96 = getPlatePreset('96-well')
    const [x, y] = wellCenter(p96, 0, 0)
    // At PlateStageX=19.0, PlateStageY=153.61 (96-well A1 aspirate):
    // hand origin = (-66.0, -46.39), carrier center = (-108.74, +17.49)
    // A1 lands directly under aspirator-head-z Row A at (-77.24, +66.99)
    expect(-108.74 + x).toBeCloseTo(-77.24, 2)
    expect(17.49 + y).toBeCloseTo(66.99, 2)
  })

  it('places HTS Transwell basal access port offset from apical well center', () => {
    const tw = getPlatePreset('96-transwell')
    const [ax, ay] = wellCenter(tw, 0, 0)
    const [bx, by] = basalPortCenter(tw, 0, 0)
    expect(bx - ax).toBeCloseTo(3.217, 2)
    expect(ay - by).toBeCloseTo(3.319, 2)
  })

  it('builds valid procedural geometries for every plate preset and skirted lid', () => {
    for (const preset of platePresets) {
      const geo = getPlateGeometries(preset)
      expect(geo.flange.getAttribute('position').count).toBeGreaterThan(0)
      expect(geo.skirtWalls.getAttribute('position').count).toBeGreaterThan(0)
      expect(geo.floor.getAttribute('position').count).toBeGreaterThan(0)
      expect(geo.topDeck?.getAttribute('position').count).toBeGreaterThan(0)
      if (preset.kind === 'transwell') {
        expect(geo.transwellTray?.getAttribute('position').count).toBeGreaterThan(0)
      }
    }

    const lid = getLidGeometries()
    expect(lid.top.getAttribute('position').count).toBeGreaterThan(0)
    expect(lid.skirt.getAttribute('position').count).toBeGreaterThan(0)
  })
})
