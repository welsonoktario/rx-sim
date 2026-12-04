import { Suspense } from 'react'
import { useGLTF } from '@react-three/drei'

function Model({ url }: { url: string }) {
  const { scene } = useGLTF(url)
  return <primitive object={scene} />
}

export function ModelShape({ url }: { url: string }) {
  return (
    <Suspense fallback={null}>
      <Model url={url} />
    </Suspense>
  )
}
