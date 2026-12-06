import { useEffect, useRef } from 'react'
import { DoubleSide, Object3D, type InstancedMesh } from 'three'
import { useLiveStore } from '@/live/liveStore'
import { basalPortCenter, getPlatePreset, wellCenter, type PlatePreset } from '@/live/platePresets'
import { highlightColor } from './highlightColor'
import { getLidGeometries, getPlateGeometries } from './plateGeometry'

/**
 * In cuscus.json, plate-stage.plate sits at z = +11 above plate-carrier (whose top is at z = +4),
 * so z = -7 in plate-stage.plate local coordinates is always flush with the carrier top surface.
 */
export const PLATE_BASE_Z = -7

type MicroplateShapeProps = {
  highlight?: boolean
}

export function MicroplateShape({ highlight = false }: MicroplateShapeProps) {
  const plateId = useLiveStore((state) => state.plateId)
  const preset = getPlatePreset(plateId)
  const geo = getPlateGeometries(preset)

  const emissive = highlightColor
  const emissiveIntensity = highlight ? 0.35 : 0
  const receiverHeight = preset.basal?.receiverHeight ?? preset.height
  const floorZ = 0.6
  const deckZ = receiverHeight - (preset.kind === 'rect-wells' || preset.kind === 'square-grid' ? preset.wellDepth : 1.4)

  return (
    <group position={[0, 0, PLATE_BASE_Z]}>
      {/* ANSI/SBS stepped base flange */}
      <mesh geometry={geo.flange}>
        <meshStandardMaterial
          color="#dce7ef"
          roughness={0.3}
          metalness={0.05}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Recessed plate floor */}
      <mesh geometry={geo.floor} position={[0, 0, floorZ]}>
        <meshStandardMaterial
          color="#c9dae6"
          roughness={0.35}
          metalness={0.05}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Hollow outer skirt walls */}
      <mesh geometry={geo.skirtWalls} position={[0, 0, 2.4]}>
        <meshStandardMaterial
          color="#e5eef4"
          roughness={0.25}
          metalness={0.05}
          transparent
          opacity={0.82}
          emissive={emissive}
          emissiveIntensity={emissiveIntensity}
        />
      </mesh>

      {/* Kind-specific well deck & walls */}
      {geo.topDeck && (
        <mesh geometry={geo.topDeck} position={[0, 0, deckZ]}>
          <meshStandardMaterial
            color={preset.kind === 'transwell' ? '#cfe0ec' : '#eef4f8'}
            roughness={0.22}
            metalness={0.04}
            emissive={emissive}
            emissiveIntensity={emissiveIntensity}
          />
        </mesh>
      )}

      {preset.kind === 'circle-wells' && <CircularWellInstances preset={preset} />}
      {preset.kind === 'transwell' && (
        <TranswellAssembly preset={preset} trayGeometry={geo.transwellTray!} />
      )}
      {preset.kind === 'square-grid' && <SquareGridDividers preset={preset} />}
    </group>
  )
}

function CircularWellInstances({ preset }: { preset: PlatePreset }) {
  const tubeRef = useRef<InstancedMesh>(null)
  const bottomRef = useRef<InstancedMesh>(null)
  const count = preset.rows * preset.cols
  const radius = preset.wellRowSize / 2
  const segments = preset.wellRowSize > 20 ? 32 : 16
  const tubeCenterZ = preset.height - preset.wellDepth / 2
  const bottomZ = preset.height - preset.wellDepth + 0.15

  useEffect(() => {
    const dummy = new Object3D()
    let idx = 0
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [x, y] = wellCenter(preset, r, c)
        dummy.position.set(x, y, tubeCenterZ)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        tubeRef.current?.setMatrixAt(idx, dummy.matrix)

        dummy.position.set(x, y, bottomZ)
        dummy.rotation.set(0, 0, 0)
        dummy.updateMatrix()
        bottomRef.current?.setMatrixAt(idx, dummy.matrix)
        idx++
      }
    }
    if (tubeRef.current) tubeRef.current.instanceMatrix.needsUpdate = true
    if (bottomRef.current) bottomRef.current.instanceMatrix.needsUpdate = true
  }, [preset, tubeCenterZ, bottomZ])

  return (
    <>
      <instancedMesh ref={tubeRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[radius, radius * 0.94, preset.wellDepth, segments, 1, true]} />
        <meshStandardMaterial color="#d9e6f0" roughness={0.25} side={DoubleSide} />
      </instancedMesh>
      <instancedMesh ref={bottomRef} args={[undefined, undefined, count]}>
        <circleGeometry args={[radius * 0.94, segments]} />
        <meshStandardMaterial color="#b3cadb" roughness={0.35} />
      </instancedMesh>
    </>
  )
}

function TranswellAssembly({
  preset,
  trayGeometry,
}: {
  preset: PlatePreset
  trayGeometry: NonNullable<ReturnType<typeof getPlateGeometries>['transwellTray']>
}) {
  const basal = preset.basal!
  const receiverRef = useRef<InstancedMesh>(null)
  const insertRef = useRef<InstancedMesh>(null)
  const membraneRef = useRef<InstancedMesh>(null)
  const portRingRef = useRef<InstancedMesh>(null)

  const count = preset.rows * preset.cols
  const apicalRadius = preset.wellRowSize / 2
  const receiverRadius = basal.receiverDiameter / 2
  const portRadius = basal.portDiameter / 2
  const insertTopZ = preset.height
  const insertCenterZ = insertTopZ - preset.wellDepth / 2
  const membraneZ = insertTopZ - preset.wellDepth + 0.2
  const receiverCenterZ = basal.receiverHeight - basal.receiverDepth / 2

  useEffect(() => {
    const dummy = new Object3D()
    let idx = 0
    for (let r = 0; r < preset.rows; r++) {
      for (let c = 0; c < preset.cols; c++) {
        const [ax, ay] = wellCenter(preset, r, c)
        const [bx, by] = basalPortCenter(preset, r, c)

        dummy.position.set(ax, ay, receiverCenterZ)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        receiverRef.current?.setMatrixAt(idx, dummy.matrix)

        dummy.position.set(ax, ay, insertCenterZ)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        insertRef.current?.setMatrixAt(idx, dummy.matrix)

        dummy.position.set(ax, ay, membraneZ)
        dummy.rotation.set(0, 0, 0)
        dummy.updateMatrix()
        membraneRef.current?.setMatrixAt(idx, dummy.matrix)

        dummy.position.set(bx, by, basal.receiverHeight + 0.6)
        dummy.rotation.set(Math.PI / 2, 0, 0)
        dummy.updateMatrix()
        portRingRef.current?.setMatrixAt(idx, dummy.matrix)
        idx++
      }
    }
    if (receiverRef.current) receiverRef.current.instanceMatrix.needsUpdate = true
    if (insertRef.current) insertRef.current.instanceMatrix.needsUpdate = true
    if (membraneRef.current) membraneRef.current.instanceMatrix.needsUpdate = true
    if (portRingRef.current) portRingRef.current.instanceMatrix.needsUpdate = true
  }, [preset, basal.receiverHeight, receiverCenterZ, insertCenterZ, membraneZ])

  return (
    <group>
      {/* Lower receiver well cavities */}
      <instancedMesh ref={receiverRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[receiverRadius, receiverRadius * 0.95, basal.receiverDepth, 14, 1, true]} />
        <meshStandardMaterial color="#b7d3e6" transparent opacity={0.55} side={DoubleSide} />
      </instancedMesh>

      {/* Upper HTS Transwell polycarbonate insert tray */}
      <mesh geometry={trayGeometry} position={[0, 0, preset.height - 2.2]}>
        <meshStandardMaterial color="#f5f7f9" roughness={0.28} metalness={0.02} />
      </mesh>

      {/* 96 hanging Transwell apical insert baskets */}
      <instancedMesh ref={insertRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[apicalRadius, apicalRadius * 0.92, preset.wellDepth, 14, 1, true]} />
        <meshStandardMaterial color="#ffffff" roughness={0.22} side={DoubleSide} />
      </instancedMesh>

      {/* 96 porous translucent polycarbonate membrane bottoms */}
      <instancedMesh ref={membraneRef} args={[undefined, undefined, count]}>
        <circleGeometry args={[apicalRadius * 0.92, 14]} />
        <meshStandardMaterial color="#e0f2fe" roughness={0.45} transparent opacity={0.85} side={DoubleSide} />
      </instancedMesh>

      {/* 96 basal pipette access port sleeves */}
      <instancedMesh ref={portRingRef} args={[undefined, undefined, count]}>
        <cylinderGeometry args={[portRadius, portRadius, 2.2, 10, 1, true]} />
        <meshStandardMaterial color="#93c5fd" roughness={0.3} side={DoubleSide} />
      </instancedMesh>
    </group>
  )
}

function SquareGridDividers({ preset }: { preset: PlatePreset }) {
  const rowWallThick = Math.max(0.4, preset.rowPitch - preset.wellRowSize)
  const colWallThick = Math.max(0.4, preset.colPitch - preset.wellColSize)
  const gridW = (preset.rows - 1) * preset.rowPitch + preset.wellRowSize + rowWallThick
  const gridL = (preset.cols - 1) * preset.colPitch + preset.wellColSize + colWallThick
  const [firstX, firstY] = wellCenter(preset, 0, 0)
  const [lastX, lastY] = wellCenter(preset, preset.rows - 1, preset.cols - 1)
  const centerX = (firstX + lastX) / 2
  const centerY = (firstY + lastY) / 2
  const wallZ = preset.height - preset.wellDepth / 2

  const rowWalls: number[] = []
  for (let r = 0; r <= preset.rows; r++) {
    rowWalls.push(firstX + preset.rowPitch / 2 - r * preset.rowPitch)
  }

  const colWalls: number[] = []
  for (let c = 0; c <= preset.cols; c++) {
    colWalls.push(firstY - preset.colPitch / 2 + c * preset.colPitch)
  }

  return (
    <group>
      {/* Recessed dark bottom under the 384 well grid for crisp depth perception */}
      <mesh position={[centerX, centerY, preset.height - preset.wellDepth + 0.1]}>
        <boxGeometry args={[gridW - 0.5, gridL - 0.5, 0.2]} />
        <meshStandardMaterial color="#a6c0d3" roughness={0.4} />
      </mesh>

      {rowWalls.map((x) => (
        <mesh key={`rx-${x}`} position={[x, centerY, wallZ]}>
          <boxGeometry args={[rowWallThick, gridL, preset.wellDepth]} />
          <meshStandardMaterial color="#edf3f7" roughness={0.22} />
        </mesh>
      ))}
      {colWalls.map((y) => (
        <mesh key={`cy-${y}`} position={[centerX, y, wallZ]}>
          <boxGeometry args={[gridW, colWallThick, preset.wellDepth]} />
          <meshStandardMaterial color="#edf3f7" roughness={0.22} />
        </mesh>
      ))}
    </group>
  )
}

export function SkirtedLidMesh({ location }: { location: 'plate' | 'claw' }) {
  const lidHeld = useLiveStore((state) => state.devices.lidHeld)
  const plateId = useLiveStore((state) => state.plateId)
  const visible = location === 'claw' ? lidHeld : !lidHeld
  if (!visible) return null

  const preset = getPlatePreset(plateId)
  const lid = getLidGeometries()
  // On plate: top sits at PLATE_BASE_Z + liddedHeight; skirt hangs 5.5 mm down over the plate rim.
  // On claw: hangs cleanly below delidder.claw (z = -5 is bottom of claw).
  const lidTopZ = location === 'claw' ? -6.5 : PLATE_BASE_Z + Math.max(preset.liddedHeight, preset.height + 1.8)

  return (
    <group position={[0, 0, lidTopZ]}>
      <mesh geometry={lid.top} position={[0, 0, -1.4]}>
        <meshStandardMaterial color="#bae6fd" transparent opacity={0.42} roughness={0.15} depthWrite={false} />
      </mesh>
      <mesh geometry={lid.skirt} position={[0, 0, -5.5]}>
        <meshStandardMaterial color="#93c5fd" transparent opacity={0.52} roughness={0.18} depthWrite={false} />
      </mesh>
    </group>
  )
}
