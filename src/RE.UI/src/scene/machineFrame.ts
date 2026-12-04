import { Matrix4 } from 'three'

// Machine frame (+X toward the back, Y plate travel, Z up) to three.js (X right, Y up, Z toward camera).
// +X toward the back is a guess shared with machine/cuscus.json; flip both if the hand-x check says otherwise.
export const machineToThree = new Matrix4().set(
  0, 1, 0, 0,
  0, 0, 1, 0,
  -1, 0, 0, 0,
  0, 0, 0, 1,
)
