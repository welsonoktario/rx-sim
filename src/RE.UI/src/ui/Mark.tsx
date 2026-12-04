const dots = [true, false, true, false, true, false, true, false, false]

export function Mark() {
  return (
    <span className="inline-flex items-center gap-2">
      <span className="grid grid-cols-3 gap-0.75" aria-hidden="true">
        {dots.map((orange, index) => (
          <span key={index} className={`size-1.5 rounded-full ${orange ? 'bg-action' : 'bg-muted'}`} />
        ))}
      </span>
      <span className="font-semibold tracking-tight">rx-sim</span>
    </span>
  )
}
