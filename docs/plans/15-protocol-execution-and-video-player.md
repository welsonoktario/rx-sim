# 15 — Full Protocol Execution, Video-Player UI & Dry-Run Compilation

## Goal Description

Enable `rx-sim` to run complete RX Cuscus protocols (validated against `Sample Protocol.protocol.json` and `protocols/sample_protocol_sw.log`) with a **video-player style UI** (scrubber timeline with chapter markers, Play/Pause/Resume, Back/Next step, Speed control, and log/protocol loading), supporting **three workflows**:

1. **Standalone `.log` playback inside `rx-sim`** — load/upload any `re-control` sequence log (`*.log`) and play/pause/step/scrub/speed with real S-curve motion and live 3D visuals, requiring no `re-control` process.
2. **Dry-run `.protocol.json` compilation via `re-control`** — `re-control` exposes lock-free, read-only compile endpoints (`ProtocolAnalyzer.CompileTimelineAsync`) returning a timed `ProtocolTimeline` JSON using real labware, calibrations, and aspirate maps. `rx-sim` loads that exact timeline into the same video player — and a future **"Simulate" button in `RE.WebUI`** plugs straight in with zero backend rework.
3. **Live execution from `re-control` over gRPC (Stage 2)** — drive all Cuscus moving axes (including plate tilt, trough probe Z/R, stirrer, and unfitted dispensers `z3..z6`) plus non-motor visual indicators (LED, gripper/lid, pumps, valves, active task/step).

All three modes preserve **strict non-blocking coexistence with real hardware**: running/previewing a protocol in `rx-sim` never acquires `re-control`'s `IActionTokenSource` or blocks real hardware boards.

```mermaid
flowchart LR
  subgraph REControl["re-control (Real Hardware or Sim Mode)"]
    PE["ProtocolExecutor / SequenceExecutor"]
    PA["ProtocolAnalyzer.CompileTimelineAsync (In-memory, NO hardware lock)"]
    API["ProtocolApiController (/compile-timeline)"]
    HW["Real Hardware (wt-stepper / wt-servo)"]
    RM["RemoteMotor ($kind: remote, *.sim.json only)"]
    Mirror["Optional RxSimEventMirror (Bounded DropOldest Channel)"]
    PE --> HW
    PE --> RM
    PE -. "non-blocking TryWrite" .-> Mirror
    API --> PA
  end

  subgraph FutureUI["Future RE.WebUI Button (Zero Coupling)"]
    Btn["Simulate button -> compile-timeline -> POST rx-sim /load-timeline -> open/iframe rx-sim"]
  end

  subgraph RxSim["rx-sim (Independent Process)"]
    GRPC["RxSimService (gRPC :50061)"]
    Parser["ProtocolLogParser (.log) + TimelineLoader (JSON)"]
    Player["ProtocolPlayer (Grouped Steps + Keyframes + Seek/Step/Speed)"]
    Sim["Simulator (10 Axes + Unfitted + Stirrer + DeviceState)"]
    Hub["SimHub + REST API (:5080, CORS-ready)"]
    UI["RE.UI (3D Viewport + Video-Player Bar + Control Panel, ?embed=1)"]

    RM -->|"Home / Move / Spin / Stop / GetStatus"| GRPC
    Mirror -. "ReportEvent (errors ignored)" .-> GRPC
    GRPC -->|"CommandSource.ReControl (yields active replay)"| Sim
    Parser --> Player
    Player -->|"CommandSource.Replay (scaled S-curve / keyframe restore)"| Sim
    Sim --> Hub
    Player --> Hub
    Hub <--> UI
  end

  Btn -. "1. compile-timeline" .-> API
  Btn -. "2. load-timeline + open" .-> Hub
```

---

## Slice Roadmap (8 Fine-Grained Slices in 4 Parallel Waves)

| Slice | Title | Repo | Depends On | Verification Gate |
|---|---|---|---|---|
| **S1** | Full Cuscus Machine Model (`hand-r`, `probe-z`, `probe-r`, unfitted) | `rx-sim` | — | `dotnet test --filter MachineTests` (10 active / 14 defined axes + unfitted set) |
| **S2** | Engine Extensions (Unfitted, Nullable Homing, Spin, Devices, Keyframes) | `rx-sim` | S1 | `dotnet test --filter SimulatorTests` |
| **S3** | Protocol Script Model, `.log` Parser & JSON Timeline Loader | `rx-sim` | S1 | `dotnet test --filter ProtocolLogParserTests\|ProtocolTimelineLoaderTests` |
| **S4** | Keyframe-Backed `ProtocolPlayer` (Play/Pause/Back/Next/Seek/Speed) | `rx-sim` | S2, S3 | `dotnet test --filter ProtocolPlayerTests` (full `sample_protocol_sw.log` under `FakeTimeProvider`) |
| **S5** | Host REST API, SignalR Broadcasts, CORS & Extended gRPC | `rx-sim` | S4 | `dotnet test` (all `RE.Tests`) |
| **S6** | 3D Scene Upgrades (Rotary Axes, Stirrer, Lid Pickup/Putdown, LED, Pumps) | `rx-sim` | S1 | `pnpm typecheck && pnpm lint && pnpm test && pnpm build` |
| **S7** | Video-Player UI (`PlayerBar`, Scrubber, Chapters, Shortcuts, Devices, `?embed=1`) | `rx-sim` | S6 | `pnpm typecheck && pnpm lint && pnpm test && pnpm build` |
| **S8** | `re-control` Stage 2 (`Spin`, Non-Blocking Mirror) & Dry-Run Compile API | `re-control` | contract | `dotnet test` (`RE.Robot.Generic.Tests`, `RE.Robot.Tests`, `RE.Protocol.Tests`) + `RE.Web` build |

### Parallel Execution Waves

- **Wave 1:** `S1` ‖ `S8` (separate repos, zero file overlap)
- **Wave 2:** `S2` ‖ `S3` ‖ `S6` (`Simulator*.cs` vs `Protocol/*Parser*.cs` vs `RE.UI/src/scene/*`)
- **Wave 3:** `S4` ‖ `S7` (`ProtocolPlayer.cs` vs `RE.UI/src/protocol/*`)
- **Wave 4:** `S5` (`RE.Host` wiring + integration tests), followed by cross-repo verification

---

## Key Architectural Decisions

- **Grouped Steps + Precomputed Keyframes:** Raw `re-control` logs contain ~276 low-level items, many firing simultaneously (e.g. 14 resets at `t = 0.017 s` or parallel X+Y moves). Both `ProtocolLogParser` and `ProtocolTimelineLoader` group actions within `<= 50 ms` under the same task into **~109 playable steps** and **~15 task chapters**. `ProtocolPlayer` precomputes exact `SimulatorKeyframe` snapshots on `Load` so **Step Back** and **Scrub/Seek** restore exact axis + device states instantaneously while **Step Next** animates one meaningful step cleanly.
- **Speed Scaling:** S-curve parameters `(vel, acc, jrk)` scale by `(k, k², k³)` at playback speed `k`, compressing motion time by `1/k` with identical trajectory shape while keeping `Simulator`'s clock at `1×` real time for `re-control`.
- **Non-Blocking Real Hardware:**
  - Standalone replay & dry-run compilation never touch `re-control`'s `IActionTokenSource` or hardware boards.
  - Live remote simulation stays gated behind `*.sim.json` (absent on real instruments).
  - Optional live mirroring (`RxSim:MirrorAddress`, disabled by default) uses a bounded `DropOldest` channel (256) + 500 ms deadline with swallowed errors.
  - Inside `rx-sim`, incoming `re-control` gRPC motor commands auto-yield any active standalone replay.
- **Future `RE.WebUI` Integration:**
  1. Call `GET /api/protocol/user/{id}/compile-timeline` (Protocol Explorer) or `POST /api/protocol/user/compile-timeline` (Protocol Editor draft).
  2. `POST` the returned JSON to `http://<rx-sim>:5080/api/protocol/load-timeline` with `{ timeline, autoPlay: true }`.
  3. Open `rx-sim` in a new tab or embed `<iframe src="http://<rx-sim>:5173/?embed=1" />`.

See [15-handover-walkthrough.md](15-handover-walkthrough.md) for the completed implementation summary, follow-up 3D improvements, and verification results.
