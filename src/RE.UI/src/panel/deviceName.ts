export function groupLabel(device: string) {
  const group = device.split('.')[0].replaceAll('-', ' ')
  return group.charAt(0).toUpperCase() + group.slice(1)
}

export function shortName(device: string) {
  return device.split('.').slice(1).join('.') || device
}
