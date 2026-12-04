# 06 — Simulator

**Goal:** all moving motors can move, home and stop inside `RE.Engine`, with no network yet.

**Needs:** 03 (machine) and 05 (motion math). Read [00-overview](00-overview.md) first.

**Read first:** `D:\RX\re-control\src\RE.Robot.Generic\Motor\Simulated\SimulatedMotor.cs`. rx-sim copies its rules, listed below.

## Build

**`src/RE.Engine/Simulator.cs`:** `Simulator(Machine machine, TimeProvider time)`.
- **Per axis it keeps:** `Position`, `Moving`, `Homing`, `Homed`, `LastFrom` (`Panel` or `ReControl`), and the move in progress (its S-curve, start time, and a `TaskCompletionSource` for whoever is waiting).
- **Methods:**
  - `Task<MoveResult> MoveAsync(string device, double position, MoveSpeed? speed, CommandSource from, CancellationToken token)`
    - Missing speed values use the axis's fallback values from the machine file.
    - If `token` is cancelled, the axis stops. That is how a cancelled gRPC call stops a move in plan 09.
  - `HomeAsync(device, from, token)`, `Stop(device, from)`, `HomeAll(from)`.
  - `Tick()`: finishes moves whose time is up and completes their waiting task.
  - `Snapshot()`: every axis's state as plain records, safe to send as JSON.
- **The position during a move** is worked out from the move's start time and its S-curve. It is not stepped, so no error builds up.
- **One lock guards all state.** Add the comment `// ponytail: one lock for all axes; fine for 11 motors`.

**Rules (copied from `SimulatedMotor`):**
- Each axis starts at 0 and not homed.
- A target outside `min…max` is refused with `MoveResult(false, "position out of range")`. re-control's "free" moves get the same check, so the simulator takes no limit flag, and gRPC ignores `use_limit`. Speed values are not checked here; re-control checks them on its side.
- A new move on a moving axis replaces the old one. The old caller gets `MoveResult(true)`, "overridden by move".
- `HomeAsync` replaces any move, goes to 0 at the homing speed, then sets `Homed`.
- A move on an axis that is homing is refused.
- `Stop` ends the move where it is, and the waiting caller gets `MoveResult(false, "stopped")`.
- An unknown device is refused with a clear message.

## Step 0: clear the old code

- Delete `tests/RE.Tests/SimulatorTests.cs`.
- In `Simulator.cs`, every public method body becomes `throw new NotImplementedException()`: `MoveAsync`, `HomeAsync`, `HomeAll`, `Stop`, `Tick` and `Snapshot`.
- Keep `SimulatorTypes.cs`: `CommandSource`, `MoveResult`, `MoveSpeed` and `AxisState`.

## Tests, in order (`tests/RE.Tests/SimulatorTests.cs`)

**The test machine:** the tests build a small machine inline instead of reading the real file. That keeps the numbers below steady when the real file changes.
- **`test.slide`:** min −1, max 270, velocity 300, acceleration 550, jerk 2000. These are the plate-rocking speeds from the sample log. Homing velocity 100, acceleration 1000.
- **`test.other`:** a second axis with any sensible numbers, for Home all.

Time moves forward with `FakeTimeProvider.Advance`, then a call to `Tick()`.

1. **`NewAxisStartsAtZeroAndNotHomed`:** the snapshot shows position 0, not moving, not homed.
2. **`MoveTakesAsLongAsInTheSampleLog`:**
   - Move to −1 and let it finish.
   - Move to 270 with no speeds given, so the fallbacks (the log speeds) apply.
   - After 1.6 s it is still moving, between −1 and 270.
   - After 1.95 s it answers ok, sits at 270 and has stopped. The log took 1.785 s; the window allows ±0.15 s.
3. **`OutOfRangeIsRefused`:** 300 is refused with `"position out of range"`. The position stays at 0.
4. **`UnknownDeviceIsRefused`:** the error names the device.
5. **`GivenSpeedIsUsed`:** at velocity 30, a move to 270 is still moving after 5 s. At most 30 mm/s, it needs at least 9 s.
6. **`SecondMoveReplacesTheFirst`:** the first caller gets ok, and the axis ends at the second target.
7. **`StopHaltsTheAxisWhereItIs`:**
   - It answers `(false, "stopped")`.
   - The position is between start and target, and stays there as time goes on.
8. **`CancelledTokenStopsTheAxis`:** it answers not ok and stops moving, and the position stays where it was.
9. **`HomeEndsAtZeroAndHomed`:** `Homing` is true during the home. At the end the axis is at 0 and `Homed`, and the answer is ok.
10. **`MoveWhileHomingIsRefused`.**
11. **`HomeAllHomesEveryAxis`:** both test axes end at 0 and homed.
12. **`LastCommandSourceIsRemembered`:** after a move from `ReControl`, the snapshot shows `LastFrom = ReControl`.

## Done when (the user checks)

`dotnet build` and `dotnet test` pass, and each test was seen failing before its code was written.

## Not in this plan

SignalR, gRPC, the browser.
