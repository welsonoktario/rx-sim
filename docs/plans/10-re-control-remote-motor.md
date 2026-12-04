# 10 — re-control remote motor

**Goal:** re-control drives one motor (plate hand Y) in rx-sim from end to end. This proves the hardest link early.

**Needs:** 09. Read [00-overview](00-overview.md) first.

**Repository:** `D:\RX\re-control`, on a new branch off `develop`: `feature/rx-sim-remote-motor`. Read `D:\RX\re-control\CLAUDE.md` first; it covers code style, NUnit, Shouldly, FakeItEasy and where test packages go. Do not commit unless the user asks.

**Read first:**
- `src/RE.Robot/Motor/IMotor.cs`
- `src/RE.Robot.Generic/Motor/Simulated/SimulatedMotor.cs` and `SimulatedMotorSettings.cs`
- `src/RE.Robot.Generic/Motor/MotorSettings.cs`, which lists the `$kind` values
- `src/RE.Robot.Generic/Factory/MotorFactory.cs`
- `src/RE.Robot.Generic/Firmware/NeoPixel/NeoPixelController.cs`, the existing gRPC client pattern
- `src/RE.Robot.Generic/RE.Robot.Generic.csproj`, where the NeoPixel proto is registered

## Build

- **`src/RE.Robot.Generic/Motor/Remote/RemoteMotorSettings.cs`:** inherits `MotorSettings`. Adds an `Address` setting, default `http://localhost:50061`.
- **`src/RE.Robot.Generic/Motor/Remote/RemoteMotor.cs`:** implements `IMotor` and inherits `TrackedDeviceSim`, like `SimulatedMotor`.
  - **The rx-sim client is passed in:** an internal constructor takes an `RxSim.RxSimClient`, and `MotorFactory` builds the client from `Address`. That lets tests fake the client.
  - **Before calling rx-sim:** check limits the way `SimulatedMotor.TryValidate` does. Fill in missing speed values through the converters (`ToNativeOrFallback`), then send them in engineering units.
  - **These go to rx-sim:**
    - `HomeAsync` → `Home`
    - `MoveAbsAsync` / `MoveRelAsync` → `Move`, with relative distances turned into absolute positions first
    - `MoveAbsFreeAsync` / `MoveRelFreeAsync` → `Move` with `use_limit = false`
    - `MoveToLowerAsync` / `MoveToUpperAsync` → `Move` to the position limit
    - `Abort` → cancel any waiting call first, then `Stop`. If it went the other way round, rx-sim's "stopped" answer could reach the caller before the cancel and show up as an error popup.
    - `GetPosition`, `GetEncoderPosition`, `IsMoving`, `IsHoming`, `IsHomed` → `GetStatus`
  - **`MoveNoTargetAsync`:** only the "to the limit" case is supported. Otherwise it throws "not supported yet".
  - **Cancelling:** a cancelled token cancels the gRPC call and ends in `OperationCanceledException`, the same as `SimulatedMotor`.
  - **Failures:** a failed call (rx-sim not running, or the move refused) becomes a `MotorException` that carries rx-sim's error text. Limit checks done before sending reuse `SimulatedMotorErrorHelper`.
  - **Status reads** are blocking calls with a 2 s deadline. Add the comment `// ponytail: blocking status call per read; switch to a status stream if reads get frequent`.
- **`MotorSettings.cs`:** add `[JsonDerivedType(typeof(RemoteMotorSettings), "remote")]`.
- **`MotorFactory.CreateMotor`:** add a `RemoteMotorSettings` case. It uses the **Sim** tracing map (`Sim.ContainsDevice`), the same check as `SimulatedMotor`; otherwise startup throws `RobotDeviceTracingMapNotFoundException`.
- **The proto:** copy rx-sim's `proto/rxsim.proto` to `src/RE.Robot.Generic/Motor/Remote/proto/rxsim.proto`.
  - Change `csharp_namespace` to suit re-control, e.g. `Formulatrix.RE.Robot.Generic.Motor.Remote.Contract`.
  - Register it in `RE.Robot.Generic.csproj` with `GrpcServices="Client"`, next to the NeoPixel one.
  - Add a top comment saying rx-sim owns the original.
- **Settings test** (already there, kept): `test/RE.Robot.Generic.Tests/Motor/RemoteMotorSettingsTests.cs` checks that a motor JSON with `"$kind": "remote"` loads as `RemoteMotorSettings`.

## Step 0: clear the old code

- In `RemoteMotor.cs`, every `IMotor` method body becomes `throw new NotImplementedException()`.
- Add the internal constructor that takes the client, and make the factory use it.
- Keep the settings, the proto, the `MotorSettings` and factory changes, and the settings test.

## Tests, in order (`test/RE.Robot.Generic.Tests/Motor/RemoteMotorTests.cs`)

**Setup:**
- Fake `RxSim.RxSimClient` with FakeItEasy. Its methods are virtual, and `DynamicProxyGenAssembly2` can already see internals.
- Answers go back through the public `AsyncUnaryCall<T>` constructor; one small helper keeps that tidy.
- Build the motor like `SimulatedMotorTests.cs` does, with plate hand Y's limits: −1…270.
- Checking the message sent to the fake is fine here. That message is the behaviour, because rx-sim is outside the system.

1. **`MoveAbsSendsTheTargetWithFallbackSpeeds`:** `MoveAbsAsync(200)` with default speeds sends `Move`: target 200, `use_limit` true, and the fallback speeds from the converters in engineering units. The expected numbers are written out as plain values.
2. **`OutOfRangeIsRefusedBeforeSending`:** `MoveAbsAsync(300)` throws `MotorException` (`MoveRejected`), and nothing is sent.
3. **`MoveRelBecomesAnAbsoluteTarget`:** `GetStatus` reports 50. `MoveRelAsync(20)` sends target 70.
4. **`FreeMoveSendsNoLimit`:** `MoveAbsFreeAsync` sends `use_limit` false.
5. **`MoveToLowerAndUpperSendTheLimits`:** they send −1 and 270.
6. **`RefusedMoveCarriesRxSimText`:** the fake answers `ok = false, "position out of range"`. The caller gets a `MotorException` containing that text.
7. **`RxSimDownGivesMotorErrorNotHang`:** the fake throws `RpcException(Unavailable)`. The caller gets a `MotorException`.
8. **`CancelledTokenEndsInOperationCanceled`:** cancelling the caller's token cancels the call and throws `OperationCanceledException`.
9. **`AbortDuringMoveEndsInCancel`:** start a move whose fake answer waits. When the fake gets `Stop`, it answers the move with `ok = false, "stopped"`. After `Abort()`, the caller gets the same exception `SimulatedMotorTests.Abort_When_Moving_Should_Throws` expects (`TaskCanceledException`), not a `MotorException`. This test drives the cancel-first order.
10. **`HomeSendsHome`:** `HomeAsync` sends `Home`. With no `homing` settings, it throws re-control's "homing not supported" error.
11. **`StatusReadsComeFromRxSim`:** `GetPosition`, `IsMoving`, `IsHoming` and `IsHomed` return what `GetStatus` reports.
12. **`MoveNoTargetWithoutLimitIsNotSupported`:** it throws `NotSupportedException`.

**Switching it on (local edit only, never committed):** in `src/RE.Robot.Cuscus/config/system-cuscus/robot/plate-stage.sim.json`, set `hand-y` to:

```json
{ "$kind": "remote", "address": "http://localhost:50061" }
```

Limits and units still come from `plate-stage.json`, because the override only replaces what it names.

## Done when (the user checks)

1. **Build and test:** `dotnet build` and the new tests pass (`dotnet test test/RE.Robot.Generic.Tests -c Release --filter Remote`), and each test was seen failing before its code was written.
2. **Start both:** with the local switch on, start rx-sim first (`dotnet run --project src/RE.Host`, and `pnpm dev` in `src/RE.UI`). Then run re-control's `RE.Web` in Debug and log in as admin/admin.
3. **Move from re-control:** in Manual Control, move plate stage Y to 200.
   - The 3D plate hand moves.
   - The rx-sim panel says "last command from: re-control".
   - re-control shows the move done at 200.
4. **Stop from re-control:** press Stop in re-control during a long move. The 3D hand stops too, and re-control shows no error popup.
5. **rx-sim goes away:** stop `RE.Host` during a move. re-control shows an error and does not hang.

## Not in this plan

Switching other motors to `remote` (stage 2), and any other device type.
