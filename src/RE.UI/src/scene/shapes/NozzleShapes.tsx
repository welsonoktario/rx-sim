import { useEffect, useRef } from 'react'
import { MathUtils, Object3D, type InstancedMesh } from 'three'
import { useLiveStore } from '@/live/liveStore'
import { highlightColor } from './highlightColor'

const ROW_COUNT = 8
const ROW_PITCH = 9.0
const ROW_START_X = -31.5
const ASP_BLOCK_COLS = 11
const ASP_BLOCK_START_Y = -45.0
const DISPENSER_ANGLE_RAD = MathUtils.degToRad(20)

const rowOffsets = Array.from({ length: ROW_COUNT }, (_, r) => ROW_START_X + r * ROW_PITCH)

type NozzleProps = {
  highlight?: boolean
  activeGlow?: string | null
}

/**
 * 11-column x 8-row = 88 straight vertical stainless-steel aspirator needles + manifold block.
 * Dimensions from re-control nozzle.ref.json (asp-all-a12, outer-diameter 0.7112 mm, angle 0 deg).
 */
export function AspiratorBlockShape({ highlight = false }: NozzleProps) {
  const collarRef = useRef<InstancedMesh>(null)
  const needleRef = useRef<InstancedMesh>(null)
  const count = ROW_COUNT * ASP_BLOCK_COLS
  const emissive = highlightColor
  const emissiveIntensity = highlight ? 0.45 : 0

  useEffect(() => {
    const dummy = new Object3D()
    let idx = 0
    for (let r = 0; r < ROW_COUNT; r++) {
      const x = ROW_START_X + r * ROW_PITCH
      for (let c = 0; c < ASP_BLOCK_COLS; c++) {
        const y = ASP_BLOCK_START_Y + c * ROW_PITCH

        dummy.position.set(x, y, 1.2)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        collarRef.current?.setMatrixAt(idx, dummy.matrix)

        dummy.position.set(x, y, -4.0)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        needleRef.current?.setMatrixAt(idx, dummy.matrix)
        idx++
      }
    }
    if (collarRef.current) collarRef.current.instanceMatrix.needsUpdate = true
    if (needleRef.current) needleRef.current.instanceMatrix.needsUpdate = true
  }, [])

  return (
    <group>
      {/* Anodized blue aluminum manifold block */}
      <mesh position={[0, 0, 7.5]}>
        <boxGeometry args={[70, 97, 6.2]} />
        <meshStandardMaterial
          color="#2d63ad"
          roughness={0.35}
          metalness={0.45}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Brushed stainless nozzle retention plate */}
      <mesh position={[0, 0, 3.5]}>
        <boxGeometry args={[68, 95, 1.8]} />
        <meshStandardMaterial color="#b8c1ca" roughness={0.28} metalness={0.75} />
      </mesh>

      {/* 88 stepped nozzle hubs */}
      <instancedMesh ref={collarRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[1.15, 0.85, 2.8, 10]} />
        <meshStandardMaterial color="#9aa6b2" roughness={0.3} metalness={0.75} />
      </instancedMesh>

      {/* 88 straight vertical stainless capillary needles (OD ~0.85 mm, tips at z = -10.6) */}
      <instancedMesh ref={needleRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[0.45, 0.38, 13.2, 8]} />
        <meshStandardMaterial color="#e2e8f0" roughness={0.18} metalness={0.9} />
      </instancedMesh>
    </group>
  )
}

/**
 * 1-column x 8-row movable single-column aspirator with 8 straight stainless needles.
 * Dimensions from re-control nozzle.ref.json (asp-single-ext-a1: z -21.2 mm, OD 0.7112 mm, angle 0 deg).
 */
export function AspiratorColumnShape({ highlight = false, activeGlow = null }: NozzleProps) {
  const aspirating = useLiveStore((state) => Boolean(state.devices.pumps.Aspirator?.active))
  const emissive = highlight ? highlightColor : (activeGlow ?? highlightColor)
  const emissiveIntensity = highlight ? 0.5 : activeGlow ? 0.45 : 0

  return (
    <group>
      {/* Movable anodized-blue carriage manifold */}
      <mesh position={[0, 0, 7.5]}>
        <boxGeometry args={[70, 6.6, 6.2]} />
        <meshStandardMaterial
          color="#4c8ee6"
          roughness={0.32}
          metalness={0.42}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Top vacuum fitting barb */}
      <mesh position={[0, 0, 12.2]} rotation={[Math.PI / 2, 0, 0]}>
        <cylinderGeometry args={[1.8, 2.2, 3.4, 12]} />
        <meshStandardMaterial color="#cbd5e1" roughness={0.25} metalness={0.8} />
      </mesh>

      {/* Stainless nozzle retention bar */}
      <mesh position={[0, 0, 3.5]}>
        <boxGeometry args={[68, 5.4, 1.8]} />
        <meshStandardMaterial color="#bcc5ce" roughness={0.26} metalness={0.78} />
      </mesh>

      {/* 8 straight vertical stainless-steel aspirator needles */}
      {rowOffsets.map((x) => (
        <group key={x} position={[x, 0, 0]}>
          <mesh position={[0, 0, 1.2]} rotation={[Math.PI / 2, 0, 0]}>
            <cylinderGeometry args={[1.2, 0.85, 2.8, 10]} />
            <meshStandardMaterial color="#9aa6b2" roughness={0.3} metalness={0.75} />
          </mesh>
          <mesh position={[0, 0, -4.0]} rotation={[Math.PI / 2, 0, 0]}>
            <cylinderGeometry args={[0.45, 0.38, 13.2, 10]} />
            <meshStandardMaterial color="#e5ebf1" roughness={0.16} metalness={0.92} />
          </mesh>
          {aspirating && (
            <mesh position={[0, 0, -10.9]}>
              <sphereGeometry args={[0.75, 8, 8]} />
              <meshStandardMaterial color="#22d3ee" emissive="#06b6d4" emissiveIntensity={1.2} />
            </mesh>
          )}
        </group>
      ))}
    </group>
  )
}

const dispenserIndexPattern = /dispenser-head-z(\d+)$/

/**
 * 1-column x 8-row Formulatrix micro-dispenser chip with 8 nozzles angled at 20 deg.
 * Dimensions from re-control nozzle.ref.json (dsp1..6-ext-a1: z -8.8 mm, OD 0.902 mm, angle 20 deg).
 */
export function DispenserChipShape({
  partId,
  highlight = false,
}: NozzleProps & { partId: string }) {
  const match = dispenserIndexPattern.exec(partId)
  const pumpKey = match ? `Dispenser${match[1]}` : null
  const dosing = useLiveStore((state) => (pumpKey ? Boolean(state.devices.pumps[pumpKey]?.active) : false))

  const emissive = highlight ? highlightColor : dosing ? '#f59e0b' : highlightColor
  const emissiveIntensity = highlight ? 0.5 : dosing ? 0.45 : 0
  const tipLength = 4.6
  const tipOffsetY = Math.sin(DISPENSER_ANGLE_RAD) * (tipLength / 2)

  return (
    <group>
      {/* Amber PEEK microfluidic chip housing */}
      <mesh position={[0, 0, 2.0]}>
        <boxGeometry args={[70, 6.4, 4.2]} />
        <meshStandardMaterial
          color="#d99426"
          roughness={0.32}
          metalness={0.22}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Top stainless clamp strip */}
      <mesh position={[0, 0, 4.6]}>
        <boxGeometry args={[68, 4.6, 1.1]} />
        <meshStandardMaterial color="#c0c8d0" roughness={0.28} metalness={0.76} />
      </mesh>

      {/* Inlet tubing stub */}
      <mesh position={[0, 0, 6.2]} rotation={[Math.PI / 2, 0, 0]}>
        <cylinderGeometry args={[1.4, 1.7, 2.2, 10]} />
        <meshStandardMaterial color="#e2e8f0" roughness={0.3} metalness={0.65} />
      </mesh>

      {/* 8 micro-dispenser nozzles angled at 20 deg */}
      {rowOffsets.map((x) => (
        <group key={x} position={[x, 0, 0]}>
          {/* Nozzle hub collar */}
          <mesh position={[0, 0, -0.5]} rotation={[Math.PI / 2, 0, 0]}>
            <cylinderGeometry args={[1.15, 0.85, 1.6, 10]} />
            <meshStandardMaterial color="#b47b1e" roughness={0.35} metalness={0.45} />
          </mesh>
          {/* Angled 20 deg stainless micro-tip (OD ~0.9 mm) */}
          <mesh
            position={[0, tipOffsetY, -2.2]}
            rotation={[Math.PI / 2 + DISPENSER_ANGLE_RAD, 0, 0]}
          >
            <cylinderGeometry args={[0.5, 0.36, tipLength, 10]} />
            <meshStandardMaterial color="#e8edf2" roughness={0.16} metalness={0.92} />
          </mesh>
          {/* Active dispense droplet glow */}
          {dosing && (
            <mesh position={[0, tipOffsetY * 2.1, -4.6]}>
              <sphereGeometry args={[0.85, 8, 8]} />
              <meshStandardMaterial color="#38bdf8" emissive="#0284c7" emissiveIntensity={1.3} />
            </mesh>
          )}
        </group>
      ))}
    </group>
  )
}
