# 12 — Rough shapes from the renders

**Goal:** replace the guessed boxes with rough shapes measured from the product renders, so the 3D view looks like the real instrument until CAD arrives.

**Needs:** 03, 04, 11 (the UI folders). Read [00-overview](00-overview.md) first, especially the directions and "Test-first".

**Read first:**
- The renders in `docs/renders/`:

  | File | View | Measure from it |
  |---|---|---|
  | `RX Top-View.416.png` | straight down, front at the bottom | widths (Y) and depths (X) |
  | `RX Front View1.421.png`, `RX Front View1.422.png` | straight on from the front | widths (Y) and heights (Z) |
  | `RX Side View.418.png`, `RX FUll Side.png` | from the left, front on the right | depths (X) and heights (Z) |
  | `RX Right-Side View.417.png` | from the right, front on the left | depths (X) and heights (Z) |
  | `RX v5 Left Angled.png`, `RX Top-Distant View.420.png` | 3D views | cross-check only, never measure |

- `machine/cuscus.json` as it is now.

## What the renders show

- **The body is not one box:**
  - **A low base** under the whole footprint, with a recessed channel along the front where the plate travels from left to right.
  - **A tall tower** over the back-right part. Its front-top edge is cut at a slant of about 45°.
  - **The pump heads** (the dispenser module): 6, in 2 rows of 3. One row sits on the tower's flat top and one on the slant.
- **Back-left, beside the tower and lower:** the trough in its holder, the stirrer, the trough hand (a tall rounded column with the probe) and the probe cleaning station.
- **Front-left: the delidder.** A pillar stands behind the channel. An arm reaches forward from it and holds the delidder head (a white box) over the plate's start position.
- **LH head:** a large box hanging from the tower's front face, over the centre-right of the channel. The chips and nozzles sit underneath, and the LH cleaning station is in the channel below.
- **Corrections to the current file:**
  - The dispenser module moves from back-middle to back-right, on the tower.
  - The LH head is more central than the sketch shows.

## How to measure

- **Use the straight-on views only.**
- **All straight-on views share one scale:** about 0.431 mm per pixel, from the 551 mm width. The views agree with each other:
  - The top and front views show the same width in pixels (1277 and 1280).
  - The top and side views show the same depth in pixels (922 and 925).
  - The front and side views show the same height in pixels.

  Use this one scale for every view and every direction.
- **The renders don't match the spec sheet's depth and height.** At that scale the body is about 551 wide, 398 deep and 405 high (feet to pump tops). The spec sheet says 610 deep and 491 high.
  - Follow the renders, including the `frame` outline.
  - Mention the spec numbers in `frame`'s `source` until the mechanical team confirms which is right.
- **Rough is fine:** about ±20 mm. Round to whole millimetres.
- **Every new or changed number** gets `"source": "renders <view file>, measured; replace from CAD"`.
- **Keep v0's module origins:** delidder `[-1.46, -0.96, 60]` and liquid handler `[-12.46, 150.25, 113.7]`. They come from calibration and match re-control's moves; the renders only shape what is drawn around them.
  - If a render disagrees with v0 by more than about 30 mm, keep v0 and report it.

## Build

**New drawing options in the machine file** (only what the renders need):
- **`visual.cylinder`:** `[diameter, height]`, standing upright along Z and centred on `at`. Use it for:
  - the stirrer
  - the probe and the trough hand column
  - round parts only; the delidder pillar is square in the renders, so it stays a box
- **`tilt`** on a part: `[x, y, z]` in degrees, a fixed turn in the parent's frame (X back, Y right, Z up). Children turn with it. Use it for the slant and its row of pump heads.
- **Records:** add both to the records in `src/RE.Engine/Machine/`, so `/api/machine` passes them on. Add both to `src/RE.UI/src/machine/types.ts` too.
- **The 3D view** (`src/RE.UI/src/scene/`):
  - Draw cylinders in a new `shapes/CylinderShape.tsx`, picked by `PartShape`. A three.js cylinder stands along its own Y, which in the machine frame is plate travel. Turn the mesh 90° about X so it stands along Z.
  - In `MachineModel.tsx`, apply `tilt` as the group's rotation, in degrees converted to radians.
  - Moving parts keep their per-frame position as before.

**`machine/cuscus.json`:**
- **`frame`** stays the only top part, with its see-through outline of the whole body, sized from the renders.
- **The base:** several solid boxes around the channel (back part, front lip, left and right ends), because a box can't have a hole.
- **The tower:** a box for the upright part; 3 pump-head boxes on its flat top; a tilted box for the slant, with the other 3 pump heads as its children.
- **Re-place and resize from the renders:**
  - the trough area (trough, holder, stirrer, trough hand with probe, probe cleaning station)
  - the delidder pillar and arm (fixed) and its head (the moving `delidder.head-z`)
  - the LH head box, the chips and nozzles, the LH cleaning station
  - the plate carrier
- **Moving axes don't change:** same devices, parents, directions, limits and speeds. Only their `at` and their drawing may change.
- **Colours:** light greys for the body. Keep the moving parts in clearly different colours, so they stay easy to follow.

## Step 0

There is no old logic to clear. The existing tests must stay green throughout. They still hold after this plan:
- `frame` is the only top part.
- 7 and 11 axes.
- `plate-stage.hand-y` is unchanged.

## Tests, in order

1. **`ShapesAndTiltsReachTheBrowser`** (`tests/RE.Tests/MachineTests.cs`):
   - Through `WebApplicationFactory<Program>`, `GET /api/machine` returns at least one part with a `visual.cylinder` and one with a `tilt`.
   - This is red until the records carry the new fields and the file uses them.
   - Drawing them is a manual check, as the boundary table in the overview says.

## Done when (the user checks)

- `dotnet build`, `dotnet test`, `pnpm typecheck`, `pnpm lint` and `pnpm test` pass, and the new test was seen failing first.
- **Compare with the renders:** orbit the 3D view to the front, top and left, and check each one against its render:
  - base and channel at the front
  - tower with the slanted pump deck and its 6 heads at the back right
  - trough area at the back left
  - delidder at the front left
  - LH head over the centre-right
- **The moves still line up:**
  - At `?pose=plate-stage.hand-y:0` the plate sits under the delidder head.
  - At `?pose=plate-stage.hand-x:19,plate-stage.hand-y:135` it sits under the LH nozzles. These are the liquid-work positions from the sample log.
  - At `?pose=liquid-handler.main-head-z:100`, with the plate back at 0, the nozzles drop into the LH cleaning station.
- Every new or changed number has a `source`.

## Not in this plan

- Real models (CAD).
- Moving the pump heads, the trough hand or the stirrer (later stages).
- Any change to motors, the simulator or the links.
