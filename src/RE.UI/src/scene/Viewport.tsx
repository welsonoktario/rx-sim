import { Canvas } from '@react-three/fiber'
import { Grid, OrbitControls } from '@react-three/drei'
import type { Part } from '@/machine/types'
import { MachineModel } from './MachineModel'

type ViewportProps = { parts: Part[] }

export function Viewport({ parts }: ViewportProps) {
  return (
    <div className="h-full bg-[radial-gradient(circle,var(--color-ground),var(--color-surface))]">
      <Canvas camera={{ position: [0, 600, 1400], fov: 50, near: 1, far: 5000 }}>
        <hemisphereLight args={['#ffffff', '#8a8c90', 1]} />
        <directionalLight position={[500, 1000, 800]} intensity={1.5} />
        <Grid
          infiniteGrid
          cellSize={10}
          sectionSize={100}
          cellColor="#9a9c9f"
          sectionColor="#76787c"
          fadeDistance={3000}
        />
        <OrbitControls />
        <MachineModel parts={parts} />
      </Canvas>
    </div>
  )
}
