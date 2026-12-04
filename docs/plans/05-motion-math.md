# 05 — Motion math

**Goal:** re-control's own S-curve motion math inside rx-sim, so a move takes exactly as long as re-control expects.

**Needs:** 02. Independent of 03 and 04.

**Source** (in `D:\RX\re-control\src\RE.Common\Equation\`):
- `SCurveCalculatorGenerator.cs`
- `SCurveCalculator.cs`
- `MotionCalculator.cs`: `MotionCalculator`, `MotionSegment` and `MotionIllegalParameterException`

These three need nothing else from re-control. The trapezoid files are not needed.

Also see how `SimulatedMotor.cs` (`src/RE.Robot.Generic/Motor/Simulated/`) calls the planner: `GetSCurve(current, target, vel, acc, jrk)`. It always passes a jerk value; re-control uses 65000 when an axis has no jerk limit.

## Build

- **Copy the three files into `src/RE.Engine/Motion/`.**
  - Change only the namespace, to `RE.Engine.Motion`.
  - Add a header comment: `// Copied from re-control src/RE.Common/Equation/<file> (commit <hash>). Change nothing else; re-copy when re-control changes.` Use the current re-control commit (`git -C D:\RX\re-control rev-parse --short HEAD`).
- **No wrapper class.** The simulator calls `new SCurveCalculatorGenerator().Generate(posInit, posFinal, velMax, accelMax, jerkMax)` directly.

**`tests/RE.Tests/MotionTests.cs`:**
- **Start, end and overshoot:** a move starts at its start, ends at its target at `TotalTime`, and never overshoots.
- **Real timing from the sample log:** plate Y −1 → 270 at velocity 300, acceleration 550, jerk 2000 took **1.785 s** (log 10:45:47.385 → 10:45:49.170).
  - `TotalTime` must be within 0.15 s of that.
  - The slack covers the log's 100 ms update step plus overhead.
  - Hardcode the numbers, with a one-line comment naming `C:\Users\FORMULATRIX\Desktop\sample_protocol_sw.log`.

## Done when (the user checks)

`dotnet build` and `dotnet test` pass.

## Not in this plan

Motors, limits, homing.
