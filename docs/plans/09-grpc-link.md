# 09 — gRPC link

**Goal:** rx-sim answers motor calls over gRPC, the way re-control will call it in plan 10.

**Needs:** 07. Read [00-overview](00-overview.md) first.

**Read first:**
- `D:\RX\re-control\src\RE.NeoPixel.Cli\proto\neopixel.proto`, for the style re-control already uses.
- `D:\RX\re-control\src\RE.NeoPixel.Cli\RE.NeoPixel.Cli.csproj`, for how re-control registers a proto for a gRPC server.

## Build

**`proto/rxsim.proto`** (top level). rx-sim owns this file, and re-control keeps a copy (plan 10).

```
syntax = "proto3";
package rxsim;
option csharp_namespace = "RE.Host.Grpc";

service RxSim {
  rpc Home(MotorRef) returns (MoveReply);      // answers when homing is done
  rpc Move(MoveRequest) returns (MoveReply);   // answers when the move is done
  rpc Stop(MotorRef) returns (Empty);
  rpc GetStatus(MotorRef) returns (MotorStatus);
}
message MotorRef    { string device = 1; }
message MoveRequest { string device = 1; double position = 2; double velocity = 3;
                      double acceleration = 4; double jerk = 5; bool use_limit = 6; }
message MoveReply   { bool ok = 1; string error = 2; }
message MotorStatus { double position = 1; bool moving = 2; bool homing = 3; bool homed = 4; }
message Empty {}
```

A `velocity`, `acceleration` or `jerk` of 0 means "use the axis's fallback value".

**`RE.Host`:**
- Add `Grpc.AspNetCore`. Register the proto with `<Protobuf Include="..\..\proto\rxsim.proto" GrpcServices="Server" />`.
- **`RxSimService`:**
  - Every call goes to the simulator with `from = ReControl`.
  - `Move` and `Home` pass `context.CancellationToken` through, so if re-control cancels the call, the axis stops.
  - A refused move answers `ok = false` with the error; it doesn't throw.
- **Map it on the gRPC endpoint** (port 50061) only.

## Step 0: clear the old code

- Delete `tests/RE.Tests/GrpcTests.cs`.
- In `RxSimService`, every method body becomes `throw new NotImplementedException()`.
- Keep the proto, the client registration in `RE.Tests.csproj` and the port mapping.

## Tests, in order (`tests/RE.Tests/GrpcTests.cs`)

**Setup:**
- Each test starts the app in memory with `WebApplicationFactory<Program>`.
- It makes a `GrpcChannel` for `http://localhost:50061` over `factory.Server.CreateHandler()`.
- Real clock, short moves.

1. **`MoveAnswersWhenDoneAndStatusShowsIt`:**
   - `Move` `plate-stage.hand-y` to 5 with no speeds. Unset fields are 0 in a proto, so this also proves that 0 means "use the fallback".
   - It answers `ok = true`, and `GetStatus` shows position 5, not moving.
2. **`RefusedMoveAnswersNotOk`:** a move to 300 answers `ok = false` with `"position out of range"`, without throwing.
3. **`CancelledCallStopsTheAxis`:**
   - Start a move to 270 and cancel the call after about 200 ms.
   - Within 1 s, `GetStatus` shows the axis not moving, short of 270.
4. **`StopHaltsTheAxis`:** start a move to 270, then call `Stop`. `GetStatus` shows the axis not moving, short of 270.
5. **`HomeAnswersWhenHomed`:** `Home` answers ok, and `GetStatus` shows homed.
6. **`UnknownDeviceIsRefused`:** `Move` answers `ok = false`, and `GetStatus` throws `NotFound`.

## Done when (the user checks)

- `dotnet build` and `dotnet test` pass, and each test was seen failing before its code was written.
- `dotnet run --project src/RE.Host` still says it is listening on 5080 and 50061.

## Not in this plan

Any change in re-control (10).
