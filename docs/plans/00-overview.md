# rx-sim: overview

A web-based, fully 3D simulator of the RX plate washer (re-control's Cuscus / v5 instrument). Long term it **stands in for the real hardware**: re-control talks to rx-sim as if it were the machine, and the browser shows what happens in 3D.

This file holds what every plan shares. The work itself is split into small plans, each with its own check.

## The plans

| # | Plan | Needs | Done when |
|---|---|---|---|
| 01 | [UI project setup](01-ui-setup.md) | none | The Vite app in `src/RE.UI/` is tidied and shows an empty 3D scene |
| 02 | [Server setup](02-server-setup.md) | none | The .NET solution builds, `RE.Host` runs, and the UI reaches it |
| 03 | [Machine file](03-machine-file.md) | 02 | The instrument is described as data, loads in a test, and is served at `/api/machine` |
| 04 | [3D scene](04-3d-scene.md) | 01, 03 | The machine shows as boxes, laid out like the sketch |
| 05 | [Motion math](05-motion-math.md) | 02 | re-control's S-curve is copied in and matches the sample log timing |
| 06 | [Simulator](06-simulator.md) | 03, 05 | Motors move, home and stop in a test, with no network |
| 07 | [Live link](07-live-link.md) | 04, 06 | The server runs the simulator; the browser follows it live |
| 08 | [Control panel](08-control-panel.md) | 07 | Every motor has a slider, Home and Stop |
| 09 | [gRPC link](09-grpc-link.md) | 07 | rx-sim answers re-control's motor calls (in a test) |
| 10 | [re-control remote motor](10-re-control-remote-motor.md) | 09 | re-control moves plate hand Y in rx-sim from end to end |
| 11 | [UI project structure](11-ui-structure.md) | 08 | The UI code is in feature folders with Tailwind styling, and works as before |
| 12 | [Rough shapes from the renders](12-rough-shapes.md) | 04, 11 | The 3D view matches the product renders, roughly |
| 13 | [Libraries instead of hand-written plumbing](13-ui-libraries.md) | 11 | zustand, TanStack Query and es-toolkit in the UI; NUnit's own waiting in the server tests |
| 14 | [Redesign: the instrument look](14-redesign.md) | 11, 12, 13 | The page looks like the RX instrument; motors grouped, picked in 3D, Stop all on Esc |
| 15 | [Protocol execution, video-player UI & dry-run](15-protocol-execution-and-video-player.md) | 10, 14 | Full protocol replay & video-player bar, real plates/nozzles, enclosure toggle, and dry-run timeline API ([walkthrough](15-handover-walkthrough.md)) |

- **Side by side:** 01 and 02 can be built in parallel, and so can 03 and 05. Everything else goes in order.
- **Stage 1:** plans 01–10 together are the foundation. Later stages are listed at the bottom.

## Layout

```
rx-sim/
  RE.Simulator.slnx     the .NET solution (RE.Engine, RE.Host, RE.Tests)
  Directory.Build.props, global.json, .editorconfig
  machine/cuscus.json   the instrument as data
  proto/rxsim.proto     the link with re-control (rx-sim owns it)
  src/
    RE.Engine/          machine file, motion math, simulator. No web code
    RE.Host/            ASP.NET Core: web API, browser link (SignalR), gRPC for re-control
    RE.UI/              React app: 3D view and control panel
  tests/
    RE.Tests/           NUnit tests
  docs/plans/
```

- `RE.Engine` depends on nothing web-related.
- `RE.Host` uses `RE.Engine`.
- The UI talks to `RE.Host` only over HTTP and SignalR.

## Decisions

- Fresh code in `D:\RX\rx-sim`. Numbers are borrowed from the old project, `D:\RX\re-simulator-v0\asset\machines\cuscus.machine.json`, and rechecked against re-control.
- **The server is .NET 10, like re-control.** re-control's motion math is copied in unchanged.
- Positions only, no physics: parts go exactly where the motors say.
- Cuscus only.
- re-control may be changed: we add a new `remote` device type there (plan 10).
- **rx-sim runs on its own, without a browser,** so re-control always has something to talk to. The browser only watches and sends slider commands.
- **Moving in the foundation:** 7 motors by default, up to 11.
  - plate stage X and Y
  - delidder Z
  - LH head Z
  - the single aspirator column
  - the dispensers: 2 by default, up to 6
- **Fixed for now:** the 11-column aspirator block (fixed to the head), the tilt, the delidder claw, the trough probe (Z and turn), the stirrer, the trough, both cleaning stations and the dispenser module.

## Tools

**Server:**
- .NET 10 (`global.json` like re-control: `10.0.0` with `latestMinor`).
- ASP.NET Core with SignalR (the same as re-control) and `Grpc.AspNetCore`.
- NUnit + Shouldly for tests, like re-control.

**UI** (already set up by the user):
- Vite 8, React 19 with the **React Compiler**, TypeScript 7, oxlint, pnpm.
- React Three Fiber and drei; `@microsoft/signalr`.
- Vitest for the few UI tests (added in plan 07). Tests run in plain Node, with no browser stand-in.
- Tailwind v4 for page styling (added in plan 11). 3D colours come from the machine file.
- zustand (live state), TanStack Query (server data) and es-toolkit (helpers like `throttle`), added in plan 13.

**Ports:**
- `RE.Host` serves the API and SignalR on 5080 (HTTP/1.1) and gRPC on 50061 (HTTP/2).
- The UI dev server runs on 5173 and forwards `/api` and `/hub` to 5080.

## Rules every plan follows

- **Libraries first:** use a well-known library instead of writing our own plumbing, such as state, data loading, timing or retries. Add one when it replaces code we would otherwise write, not in advance.
- **Names:** use re-control's device names, `module.device`, e.g. `plate-stage.hand-y`.
- **Units:** the same as re-control's settings (mm). rx-sim does no step conversion. The S-curve timing comes out the same in any unit.
- **Directions (the machine frame):** re-control's own, so its numbers copy over unchanged.
  - Millimetres, with the origin at the plate's starting position.
  - **Y** = plate travel, left to right as seen from the front.
  - **Z** = up.
  - **X** = the short plate hand axis, front to back. Which way is plus is unknown; mark it "check".
  - On the LH, delidder and probe Z axes, a positive value moves **down**.
  - On the Z axes, re-control's "lower limit" means the lowest number, which is the top position.
- **One way into the simulator:** the browser link and the gRPC link both call the same `Simulator` methods (`MoveAsync`, `HomeAsync`, `Stop`). Never add a second path.
- **Server code:**
  - C# style follows re-control's `.editorconfig` (copied in plan 02).
  - `RE.Engine` takes time from `TimeProvider` (never `DateTime.Now` or `Stopwatch`), so tests can use a fake clock.
  - The simulator guards its state with one lock. Mark it with a `ponytail:` comment: one lock is plenty for 11 motors.
- **UI code:** folders by feature (`app`, `machine`, `live`, `scene`, `panel`, `ui`), set out in plan 11.
  - **3D positions are read every frame, never through React state,** so the screen doesn't redraw 60 times a second. They are read inside `useFrame` and applied to three.js objects through refs.
  - **React Compiler rules:**
    - A component draws only from its props, state and hooks. Never read a changing outside object while drawing.
    - Live data lives in one zustand store (`live/liveStore.ts`, plan 13). A component selects only what it shows. The 3D view reads positions in `useFrame` with `getState()`, never through the hook.
    - No hand-written `useMemo`, `useCallback` or `memo`.
  - **StrictMode runs effects twice in development,** so the SignalR connection lives in a plain module, outside components, and opens once.
- **Every guessed number says where it came from,** in a `source` field, e.g. `"user sketch; replace from CAD"`.
- **Every plan's check** includes whichever applies:
  - `dotnet build` and `dotnet test` (top level)
  - `pnpm typecheck`, `pnpm lint` and `pnpm test` (in `src/RE.UI`)
- **Building:** one `code-writer` agent per plan, test-first (below). The user runs the "Done when" check before the next plan starts.

## Test-first

Plans with logic in them (03, 06, 07, 09, 10, 12, 13) list their steps as **tests, in order**. Build them one at a time:

1. **Red:** write the next test only. Run it and watch it fail for the right reason, such as a missing behaviour or a wrong value. A typo or a compile error doesn't count as red.
2. **Green:** write just enough code to make it pass. Run the tests again.
3. Go to the next test. Don't write code for a later test early, and don't tidy up mid-loop. Tidying comes after the plan, in review.

**Where tests go.** Tests only use the public surface of these four boundaries:

| Boundary | Tests call | Catches | Misses |
|---|---|---|---|
| Engine | `MachineLoader.Load`, `Simulator` methods, with a fake clock | every motion rule, fast | anything on the network |
| Server links | the browser hub and the gRPC service, through an in-memory server | message wiring, refusals, cancel stops the axis | the real ports |
| re-control remote motor | `RemoteMotor` through `IMotor`, with a faked rx-sim client | limit checks, unit filling, cancel and error handling | the real rx-sim |
| UI live data | the live-data store module | stale or flickering panel data | 3D drawing (a manual check) |

**Rules for tests:**
- **Expected values come from outside the code:**
  - the sample log (plate Y −1 → 270 at 300 / 550 / 2000 took 1.785 s)
  - re-control's behaviour
  - the plan's own error texts
  - plain numbers

  Never work out the expected value the same way the code does. For example, don't call the S-curve to get the time a move should take.
- **Fake only at the edge of the system:** the clock, and the rx-sim client in re-control. Never fake rx-sim's own classes.
- **Name a test after what it proves,** e.g. `StopHaltsTheAxisWhereItIs`.

**Rebuilding code that already exists.** Plans 03, 06, 07, 09 and 10 were first built without tests. Each now starts with a **step 0**:
- Delete its old test file.
- Replace its logic with stubs: the public names stay, and every body is `throw new NotImplementedException()`. Everything still compiles, so the first test fails for the right reason.
- Data files, project setup and the copied S-curve stay as they are.

## Where the facts come from

**re-control** (`D:\RX\re-control`; read its `CLAUDE.md` first):
- **Motor limits, speeds and homing:** `src/RE.Robot.Cuscus/config/system-cuscus/robot/*.json`.
- **Three-position values:** `calibration/aspirator.calib.json` and `dispenser1..6.calib.json` (min 0, mid 7.8, max 29).
- **S-curve math:** `src/RE.Common/Equation/`.
- **Simulated motor behaviour:** `src/RE.Robot.Generic/Motor/Simulated/SimulatedMotor.cs`.

**Product documents** (`C:\Users\FORMULATRIX\Downloads\`):
- `RX Specifications and Requirements.zip`: the body is **551 mm wide, 491 mm high, 610 mm deep**.
- `RX V5 Instrument Overview.zip`: front, side and top view pictures (`images/image1..6.png`) naming every visible part.
- `RX V5 Concept.pdf`: mechanical design notes.
  - The tilt is a cam turned by a rotary servo, up to 20°.
  - The claw grips when unpowered.
  - Chips sit 9 mm apart.
- To read them, unzip each into its own new empty folder in the session scratchpad. Copy nothing into the project.

**The user's top-view sketch** (`C:\Users\FORMULATRIX\Pictures\Screenshots\Screenshot 2026-12-03 200940.png`). The front is the bottom edge.
- **Front, left to right:**
  - the delidder
  - the plate stage strip (the plate travels left to right)
  - the LH head over the right part of the strip, with the LH cleaning station under it
- **Plate start position:** at Y = 0 the plate sits under the delidder.
- **Back-left:** trough hand and stirrer, with the probe cleaning station beside or inside that area.
- **Back-middle:** the dispenser module (pump box). The renders correct this: it is at the back right.
- **Scale:** take only the arrangement from the sketch. Sizes come from the body size and re-control's numbers.

**Product renders** (`docs/renders/`): straight-on top, front and side views, plus two 3D views. Where they differ from the sketch, the renders win. Plan 12 lists which file is which view and how to measure from them.
- **The body:** a low base with a plate channel along the front, plus a tall tower at the back right.
- **The tower:** its flat top and its slant each carry 3 pump heads. Together they form the dispenser module.
- **The renders measure about 551 × 398 × 405 mm** (wide × deep × high). The spec sheet says 551 × 610 × 491. The renders are drawn until the mechanical team confirms (plan 12).
- **The trough area** sits at the back left, beside the tower.
- **The LH head** hangs from the tower's front face, over the centre-right of the channel.

**Sample protocol log** (`C:\Users\FORMULATRIX\Desktop\sample_protocol_sw.log`, re-control in simulation mode). Reference only.
- **Every step is logged** as `SequenceExecutor | exec ITEM, type=…Seq, arg={Target, Args, …}`, with timestamps.
- **Plate rocking** is plate Y running end to end, −1 ↔ 270, at speed 300, acceleration 550, jerk 2000. One such move took 1.785 s.
- **Lid pickup:** plate at X −1.46, Y −0.96, delidder down to 52.6.
- **Liquid work:** plate at Y ≈ 125–143, X 19, with the LH head down at 30–48.
- **Cleaning:** the plate goes back to Y 0, then the LH head drops to 90–113 into the cleaning station.
- **Missing dispensers:** re-control commands dispensers 3–6 even when only 2 are fitted.

## Later stages (after the foundation)

2. **All motors from re-control:**
   - Switch every axis to `remote`, using re-control's homing order.
   - Cover the tilt servo, the three-position heads, and "move without target".
   - Commands for dispensers that aren't fitted get "done" straight away and move nothing.
3. **CAD:** swap the boxes for real models. This should be an edit to the data file only.
4. **Other devices:**
   - Valves, pumps, gripper, peristaltic pumps.
   - Sensors that read the simulated world (plate present, lid held).
5. **World:** plates and lids move between holders, plus a "do these shapes touch" collision check.
6. **Liquid volumes** (optional).

Also later: `RE.Host` serves the built UI itself, so one program runs everything.

## What to ask the mechanical team for (CAD)

- One file per moving part:
  - frame
  - plate hand X carriage, Y carriage, tilt plate
  - delidder head and claw
  - LH main head, 11-column aspirator block, single aspirator column, each dispenser
  - trough probe Z and probe R, stirrer
  - trough, probe cleaning station, LH cleaning station, dispenser module
- All in **one shared instrument coordinate system**, in millimetres, with every part at its home position.
- The pivot point and turning axis of the tilt plate and probe R.
- A simplified version: no screws or hidden internals. STEP is fine; we convert it to GLB.
