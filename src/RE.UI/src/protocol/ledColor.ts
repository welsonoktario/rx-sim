const ledHexMap: Record<string, string> = {
  blue: '#2563eb',
  lime: '#4ade80',
  green: '#22c55e',
  red: '#ef4444',
  yellow: '#eab308',
  cyan: '#06b6d4',
  amber: '#f59e0b',
  orange: '#f97316',
  purple: '#a855f7',
  magenta: '#d946ef',
  white: '#f8fafc',
}

export function resolveLedHex(color: string): string | null {
  return ledHexMap[color.trim().toLowerCase()] ?? null
}

export function isLedActive(color: string, rainbow: boolean): boolean {
  return rainbow || (color.trim() !== '' && color.trim().toLowerCase() !== 'off')
}
