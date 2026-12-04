# 03 — Machine file

**Goal:** the instrument described as data in one file, read by the server and served to the UI.

**Needs:** 02. Read [00-overview](00-overview.md) first, especially the directions and the sketch.

**Read first:**
- `D:\RX\re-control\src\RE.Robot.Cuscus\config\system-cuscus\robot\plate-stage.json`, `delidder.json`, `liquid-handler-motion.json`
- `D:\RX\re-control\src\RE.Robot.Cuscus\config\system-cuscus\reference\nozzle.ref.json` (where each chip sits)
- `D:\RX\re-simulator-v0\asset\machines\cuscus.machine.json`: module positions and nozzle-chip geometry
- The overview pictures (unzip into a new empty scratchpad folder) and the user's sketch

## Build

**`machine/cuscus.json`** (camelCase keys):
- A top-level `"dispensers": 2` (1 to 6).
- A flat list of `parts`. Each part has:
  - `id`, `parent` (none for `frame`), `at` (offset from its parent, in mm)
  - `visual`: `{ "box": [x, y, z], "color": "#…" }` or `{ "model": "models/x.glb" }`. Plan 12 adds `{ "cylinder": [diameter, height] }`.
  - `tilt` (optional, added in plan 12): a fixed turn `[x, y, z]` in degrees
  - `source`: where its numbers came from
  - `axis` (moving parts only):
    - `device`
    - `type`: `"slide"` for now
    - `direction`: a unit vector in the parent's frame
    - `min`, `max`
    - `velocity`, `acceleration`, `jerk`: re-control's fallback values
    - `homing`: `{ velocity, acceleration }`

**Moving parts** (limits and speeds checked against re-control):

| Part / device | Parent | Direction | Min…max | Velocity / accel / jerk | Homing |
|---|---|---|---|---|---|
| `plate-stage.hand-x` | frame | `[1,0,0]`, mark "check" | −5…24 | 31.75 / 317.5 / none | 3.2 / 32 |
| `plate-stage.hand-y` | hand-x | `[0,1,0]` | −1…270 | 220 / 2200 / 4400 | 17.6 / 176 |
| `delidder.head-z` | frame | `[0,0,-1]` | −3…61.5 | 100 / 250 / none | 8 / 20 |
| `liquid-handler.main-head-z` | frame | `[0,0,-1]` | 0…113 | 100 / 200 / none | 2 / 12.5 |
| `liquid-handler.aspirator-head-z` | main-head-z | `[0,0,-1]` | −1.58…64 | 30 / 250 / none | 2 / 12.5 |
| `liquid-handler.dispenser-head-z1..6` | main-head-z | `[0,0,-1]` | −1.58…64 | 50 / 250 / none | 2 / 12.5 |

- "none" for jerk: leave it out of the file. The loader fills in re-control's defaults (below).
- A plate carrier box is a child of `hand-y`. Use the standard plate footprint, 127.76 × 85.48.

**Fixed parts:**
- **`frame`:**
  - The body, 551 along Y × 610 along X × 491 high, `"source": "spec sheet"`.
  - Place it so the plate start position (Y = 0) is under the delidder, near the left wall.
- **Children of `main-head-z`:**
  - the 11-column aspirator block
  - the chips in their 9 mm slots, from `nozzle.ref.json` (aspirator at y 99, dispensers at y 108–153)
- **The delidder claw**, a child of `head-z`.
- **The tilt plate**, a child of `hand-y`.
- **The rest** (guessed from the sketch; plan 12 re-places all of it from the renders):
  - trough hand with probe, stirrer and trough (back-left)
  - probe cleaning station (beside or inside the trough area)
  - dispenser module (back-middle)
  - LH cleaning station (under the head, below the plate's path)

**Positions:**
- From v0, mark as `"source": "v0, derived; replace from CAD"`:
  - delidder `[-1.46, -0.96, 60]`
  - liquid handler `[-12.46, 150.25, 113.7]`
- Everything placed from the sketch or pictures: `"source": "user sketch; replace from CAD"`.

**`src/RE.Engine/Machine/`:** C# records for the file (`MachineFile`, `Part`, `Axis`, `Visual`), read with `System.Text.Json` (camelCase). `MachineLoader.Load(json)` returns a `Machine`: the parts plus the list of axes.

**`RE.Host`:**
- Copies `machine/cuscus.json` into its build output, as linked content (`..\..\machine\cuscus.json` from `src/RE.Host`).
- Loads it once at start-up into a singleton `Machine`.
- `GET /api/machine` returns that machine as camelCase JSON. The UI never reads the file itself.

## Step 0: clear the old code

- Delete `tests/RE.Tests/MachineTests.cs`.
- In `MachineLoader.Load`, replace the body with `throw new NotImplementedException()`.
- Take the default acceleration (1000) and jerk (65000) off the `Axis` record. Test 4 puts them in the loader.
- Keep `machine/cuscus.json` and the records' fields as they are.

## Tests, in order (`tests/RE.Tests/MachineTests.cs`)

Small tests write their own few-part JSON inline. Only tests 1 and 3 read the real file.

1. **`RealFileLoadsWithFrameAsTheOnlyTopPart`:** the real file loads, and `frame` is the only part with no parent. The browser draws top parts see-through, so this matters.
2. **`UnknownParentIsRefused`:** a part whose `parent` doesn't exist is refused. The message names the missing parent.
3. **`DispenserCountSetsTheMotorCount`:** in the real file, `dispensers: 2` gives 7 axes and `dispensers: 6` gives 11. Dispensers above the count are dropped.
4. **`MissingSpeedsGetRecontrolDefaults`:** an axis with no `acceleration` or `jerk` gets 1000 and 65000. These are re-control's defaults, from `MotorUnitConvertersProvider.cs`.
5. **`MachineIsServedToTheBrowser`:** in the Host, through `WebApplicationFactory<Program>`, `GET /api/machine` answers with 7 axes.

## Done when (the user checks)

- `dotnet build` and `dotnet test` pass, and each test was seen failing before its code was written.
- With `RE.Host` running, http://localhost:5080/api/machine shows the machine with 7 axes.

## Not in this plan

Drawing anything. Turning axes such as the tilt or the probe turn.
