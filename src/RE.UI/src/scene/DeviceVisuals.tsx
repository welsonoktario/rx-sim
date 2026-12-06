import { useRef } from 'react'
import { useFrame } from '@react-three/fiber'
import type { MeshStandardMaterial } from 'three'
import { useLiveStore } from '@/live/liveStore'
import type { Part } from '@/machine/types'
import { SkirtedLidMesh } from './shapes/MicroplateShape'
import { PartShape } from './shapes/PartShape'

const ledOffColor = '#334155'

const ledColors: Record<string, string> = {
  blue: '#2563eb',
  lime: '#4ade80',
  green: '#22c55e',
  red: '#ef4444',
  yellow: '#eab308',
}

const dispenserPumpPattern = /^dispenser-module\.pump-(\d+)$/

function dispenserPumpKey(partId: string): string | null {
  const match = dispenserPumpPattern.exec(partId)
  return match ? `Dispenser${match[1]}` : null
}

function usePartActiveGlow(partId: string): string | null {
  const dispenserKey = dispenserPumpKey(partId)
  const isAspirator = partId === 'liquid-handler.aspirator-head-z'

  return useLiveStore((state) => {
    if (dispenserKey) return state.devices.pumps[dispenserKey]?.active ? '#38bdf8' : null
    if (isAspirator) return state.devices.pumps.Aspirator?.active ? '#22d3ee' : null
    return null
  })
}

function usePartColorOverride(partId: string): string | null {
  const isClaw = partId === 'delidder.claw'
  return useLiveStore((state) => (isClaw && state.devices.gripperClosed ? '#9a2f26' : null))
}

const enclosurePartIds = new Set([
  'frame',
  'base.back',
  'base.front-lip',
  'base.left-end',
  'base.right-end',
  'base.channel-floor',
  'tower.back',
  'tower.front',
  'dispenser-module.slant',
  'delidder.pillar',
  'liquid-handler.gantry',
])

const shroudPartIds = new Set(['liquid-handler.head', 'delidder.head'])

type DevicePartShapeProps = { part: Part; highlight?: boolean }

export function DevicePartShape({ part, highlight }: DevicePartShapeProps) {
  const activeGlow = usePartActiveGlow(part.id)
  const colorOverride = usePartColorOverride(part.id)
  const showEnclosure = useLiveStore((state) => state.showEnclosure)

  if (!showEnclosure && enclosurePartIds.has(part.id)) return null

  return (
    <PartShape
      part={part}
      highlight={highlight}
      activeGlow={activeGlow}
      colorOverride={colorOverride}
      ghost={!showEnclosure && shroudPartIds.has(part.id)}
    />
  )
}

export function LedBar() {
  const materialRef = useRef<MeshStandardMaterial>(null)
  const hueRef = useRef(0)

  useFrame((_, delta) => {
    const material = materialRef.current
    if (!material) return

    const { color, rainbow } = useLiveStore.getState().devices.led
    if (rainbow) {
      hueRef.current = (hueRef.current + delta * 0.25) % 1
      material.color.setHSL(hueRef.current, 0.85, 0.55)
      material.emissive.setHSL(hueRef.current, 0.85, 0.5)
      material.emissiveIntensity = 1.2
      return
    }

    const hex = ledColors[color.toLowerCase()]
    if (hex) {
      material.color.set(hex)
      material.emissive.set(hex)
      material.emissiveIntensity = 1.1
    } else {
      material.color.set(ledOffColor)
      material.emissive.set(ledOffColor)
      material.emissiveIntensity = 0
    }
  })

  return (
    <mesh position={[-198, 0, -145]}>
      <boxGeometry args={[4, 420, 8]} />
      <meshStandardMaterial ref={materialRef} color={ledOffColor} emissive={ledOffColor} emissiveIntensity={0} />
    </mesh>
  )
}

type LidMeshProps = { location: 'plate' | 'claw' }

export function LidMesh({ location }: LidMeshProps) {
  return <SkirtedLidMesh location={location} />
}

type PumpIndicatorProps = { pumpKey: string }

function PumpIndicator({ pumpKey }: PumpIndicatorProps) {
  const active = useLiveStore((state) => Boolean(state.devices.pumps[pumpKey]?.active))
  if (!active) return null

  return (
    <mesh position={[0, 0, 14.5]}>
      <boxGeometry args={[12, 36, 3]} />
      <meshStandardMaterial color="#38bdf8" emissive="#0284c7" emissiveIntensity={1.2} />
    </mesh>
  )
}

function StirrerMarker() {
  return (
    <mesh position={[0, 0, 20.5]}>
      <boxGeometry args={[18, 2.5, 2]} />
      <meshStandardMaterial color="#64748b" />
    </mesh>
  )
}

type PartDeviceOverlayProps = { partId: string }

export function PartDeviceOverlay({ partId }: PartDeviceOverlayProps) {
  if (partId === 'frame') return <LedBar />
  if (partId === 'plate-stage.plate') return <LidMesh location="plate" />
  if (partId === 'delidder.claw') return <LidMesh location="claw" />
  if (partId === 'trough-station.stirrer') return <StirrerMarker />

  const dispenserKey = dispenserPumpKey(partId)
  if (dispenserKey) return <PumpIndicator pumpKey={dispenserKey} />

  return null
}
