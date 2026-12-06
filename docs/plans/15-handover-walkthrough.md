# Handover Walkthrough: Protocol Execution, Video-Player UI, Real Shapes & `re-control` Integration

All planned slices (**S1–S8**) plus follow-up 3D fidelity improvements (real microplate formats, real aspirator/dispenser nozzles, enclosure toggle, and calibration-accurate LH/plate alignment) are complete and verified across both repositories.

---

## 1. Changes in `rx-sim` (Committed on `main`)

### Machine Model & Calibration Alignment
- `machine/cuscus.json`, `src/RE.Engine/Machine/{Machine,MachineFile,MachineLoader}.cs`:
  - Expanded Cuscus from 7 active / 11 defined axes to **10 active / 14 defined axes** by adding `plate-stage.hand-r` (rotary tilt, `scale: 20` deg/unit, nullable `Homing`), `trough-station.probe-r` (rotary `-10..55°`), `trough-station.probe-z` (slide `-1.58..64 mm`), and `plate-stage.plate`.
  - Added fractional speed bounds (`VelocityMin`/`Max`, `AccelerationMin`/`Max`) and `UnfittedDevices` (`dispenser-head-z3..z6` when `dispensers: 2`).
  - Aligned `liquid-handler.main-head-z` (`[-77.24, 12.63, -27.5]`), `liquid-handler.cleaning-station` (`[-108.74, 89.13, -135]`), `liquid-handler.gantry` (`Y = 89.13`), and `plate-stage.rail` (`X = -118`, `400 mm`) directly to `re-control`'s `RobotCoordinateTransformerV2`, `robot-hand-auto.calib.json` (`X = 19.0`, `Y = 252.25`), and `nozzle.ref.json`.

### Simulation Engine & Protocol Player
- `src/RE.Engine/{Simulator,SimulatorTypes}.cs`:
  - Added `CommandSource.Replay`, instant-success unfitted device handling, nullable homing rejection / `HomeAll` skip, continuous `Spin` / `SpinAsync` for `trough-station.stirrer`, non-motor `DeviceState` (LED, gripper + `LidHeld` derivation, pumps, peristaltics, valves, clean source, stirrer), and atomic `CaptureKeyframe` / `RestoreKeyframe`.
- `src/RE.Engine/Protocol/{ProtocolScript,SequenceItemMapper,ProtocolLogParser,ProtocolTimelineLoader,ProtocolStatus,ProtocolPlayer}.cs`:
  - Parses both `re-control` `.log` files (bundled `protocols/sample_protocol_sw.log`: 15 chapters, 109 grouped steps) and dry-run JSON timelines (`ProtocolTimelineDto`) into the same `ProtocolScript`.
  - Keyframe-backed `ProtocolPlayer` supporting `Play`, `Pause`, `Stop`, `StepNext`, `StepBack`, `SeekToTime`, `SeekToStep`, `SetSpeed(0.25..16)` with `(k, k², k³)` S-curve scaling, and `YieldToExternalControl`.

### Host API, SignalR & gRPC
- `proto/rxsim.proto`, `src/RE.Host/{Program,ProtocolEndpoints,RxSimService,SimHub,SimTicker}.cs`:
  - Extended `RxSim` gRPC with `Spin` and `ReportEvent`; auto-yields active standalone replay on incoming `re-control` commands; returns `Homed = true` status for unfitted dispensers.
  - Added `/api/protocol/*` REST endpoints (`samples`, `script`, `samples/{name}`, `load`, `load-timeline`, `play`, `pause`, `stop`, `step/next`, `step/back`, `seek`, `speed`), CORS for `RE.WebUI`, SignalR `"Devices"` + `"Protocol"` broadcasts, and `SimHub.StopAll`.

### 3D Visuals & Video-Player UI (`src/RE.UI/`)
- **Video-Player Bar (`src/protocol/`):** `PlayerBar`, `ChaptersDrawer`, `usePlayerShortcuts` (`Space`, `←`/`→`, `Shift+←`/`→`), `DeviceStatusSection`, `protocolApi`, floating caption pill, `?embed=1` mode for future `RE.WebUI` iframe embedding.
- **Real Microplate Formats (`src/live/platePresets.ts`, `src/scene/shapes/{plateGeometry,MicroplateShape}.tsx`):**
  - Parametric ANSI/SBS geometry (base flange, A1 chamfer, hollow skirt, height-adaptive translucent `SkirtedLidMesh`) for **1-Well Rect**, **4-Well Rect**, **6-Well Round**, **6-Well Square**, **8-Well Rect**, **96-Well Round**, **96 HTS Transwell** (receiver plate + white polycarbonate insert tray with 96 membrane cups + 96 offset basal access ports), and **384-Well Square**, auto-matched from loaded protocol labware or manually selectable in `Devices`.
- **Real Nozzle Assemblies (`src/scene/shapes/NozzleShapes.tsx`):**
  - 88-needle (`11 × 8`) straight stainless `AspiratorBlockShape`, 8-needle straight `AspiratorColumnShape` (cyan tip indicators when aspirating), and 8-nozzle `20°`-angled PEEK `DispenserChipShape` (blue dosing droplets when active).
- **Show / Hide Enclosure (`TopBar`, `DeviceStatusSection`, `DeviceVisuals`, `BoxShape`):**
  - Hides static outer housing (`frame`, `base.*`, `tower.*`, `dispenser-module.slant`, `delidder.pillar`, `liquid-handler.gantry`) and ghosts moving head shrouds (`liquid-handler.head`, `delidder.head`) so moving axes and nozzles are unobstructed.
- **Formatting (`.editorconfig`):** C# (`[*.cs]`) uses 4-space indentation; all other files (`*csproj`, `.json`, `.ts`, `.tsx`, `.proto`) use 2-space indentation.

---

## 2. Changes in `re-control` (Local Workspace `~/Documents/Work/re-control`)

> Note: `~/Documents/Work/re-control` is a non-git snapshot on this machine; apply these files to a branch off `develop` when merging upstream.

- **Plan 10 + Stage 2 Remote Motor (`src/RE.Robot.Generic/Motor/Remote/`):**
  - `proto/rxsim.proto` (linked with `GrpcServices="Client"` in `RE.Robot.Generic.csproj`), `RemoteMotorSettings.cs` (`$kind: "remote"`, default `http://localhost:50061`), `RemoteMotor.cs` (`Home`, `Move`, `Spin` for `MoveNoTargetAsync(..., useLimit: false)`, `Stop`, `GetStatus`, cancel-first `Abort`).
  - Registered in `MotorSettings.cs` and `MotorFactory.cs` (using `Sim` tracing map).
  - Tests: `test/RE.Robot.Generic.Tests/Motor/{RemoteMotorSettingsTests,RemoteMotorTests}.cs`.
- **Opt-In Non-Blocking Live Event Mirror:**
  - `src/RE.Robot/SequenceExecution/ISequenceObserver.cs` + optional hook in `SequenceExecutor.cs`.
  - `src/RE.Robot.Generic/Motor/Remote/RxSimEventMirror.cs` (wired via optional `RxSim:MirrorAddress` in `RE.Web/Program.cs`, `RE.App/ServiceExtensions.cs`, and `RE.Robot.{Cuscus,Alpaca,Bobcat}/RobotCoreServices.cs`; disabled by default; bounded `DropOldest` channel with swallowed errors so hardware never blocks).
  - Tests: `test/RE.Robot.Generic.Tests/Motor/RxSimEventMirrorTests.cs`.
- **Lock-Free Dry-Run Protocol Timeline Compiler:**
  - `SequenceEstimator.Trace(...)` (`RE.Robot`), `SequenceTraceCmd` + `SequenceTraceCmdHandler` (`RE.Robot.Generic`), `ProtocolSequenceAgent.Trace(...)`, `ProtocolAnalyzer.CompileTimelineAsync(...)` (`RE.Protocol`), `ProtocolService.CompileUserProtocolTimelineAsync(...)` (`RE.App`).
  - Endpoints on `ProtocolApiController` (`RE.Web`, `PolicyAction.Read`, zero hardware lock):
    - `GET /api/protocol/user/{protocolId}/compile-timeline`
    - `POST /api/protocol/user/compile-timeline`
  - Tests: `test/RE.Robot.Tests/SequenceEstimatorTests.cs`, `test/RE.Protocol.Tests/ProtocolAnalyzerTests.cs`, `test/RE.App.Tests/Services/ProtocolServiceTests.cs`.

---

## 3. Verification Results

| Target | Command | Result |
|---|---|---|
| `rx-sim` Backend | `dotnet test tests/RE.Tests/RE.Tests.csproj` | **56 / 56 passed**, 0 warnings, 0 errors |
| `rx-sim` UI Typecheck | `cd src/RE.UI && pnpm typecheck` | **Passed**, 0 errors |
| `rx-sim` UI Lint | `cd src/RE.UI && pnpm lint` | **Passed**, 0 warnings, 0 errors (43 files) |
| `rx-sim` UI Tests | `cd src/RE.UI && pnpm test` | **27 / 27 passed** (`liveStore`, `protocolApi`, `platePresets`) |
| `rx-sim` UI Build | `cd src/RE.UI && pnpm build` | **Passed** |
| `re-control` Generic | `dotnet test test/RE.Robot.Generic.Tests -c Release` | **950 / 950 passed**, 0 warnings |
| `re-control` Robot | `dotnet test test/RE.Robot.Tests -c Release` | **171 / 171 passed**, 0 warnings |
| `re-control` Protocol | `dotnet test test/RE.Protocol.Tests -c Release` | **1439 / 1439 passed**, 0 warnings |
| `re-control` App | `dotnet test test/RE.App.Tests -c Release --filter "ProtocolServiceTests\|FiledSequenceTests"` | **274 / 274 passed**, 0 warnings |
| `re-control` Web | `RE.Web` Release build (`-p:DisableGitVersionTask=true`) | **Passed**, 0 warnings, 0 errors |

---

## 4. Quick Start

```bash
# Terminal 1 — simulator server (HTTP/SignalR :5080, gRPC :50061)
dotnet run --project src/RE.Host

# Terminal 2 — simulator web UI (:5173)
cd src/RE.UI && pnpm dev
```

Open `http://localhost:5173` (or `http://localhost:5173/?embed=1` for embedded mode), choose **`sample_protocol_sw.log`** in the bottom player bar (or upload a `.log` / compiled timeline `.json`), toggle **Hide enclosure** to inspect nozzles & plates clearly, and use **`Space`** (Play/Pause), **`←` / `→`** (Step Back/Next), **`Shift+←` / `Shift+→`** (Chapters), timeline scrubbing, and **`0.25×`–`8×`** speed.
