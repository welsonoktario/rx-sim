# 07 — Live link

**Goal:** `RE.Host` runs the simulator all the time, and the browser shows its motors moving live.

**Needs:** 04 (3D scene) and 06 (simulator). Read [00-overview](00-overview.md) first.

**Read first:** `D:\RX\re-control\src\RE.Web\Hubs\ManualControlHub.cs`, for how re-control writes a hub.

## Build

**`RE.Host`:**
- **The simulator** is a singleton, created with `TimeProvider.System` and the loaded machine.
- **`SimTicker`, a `BackgroundService`:**
  - A `PeriodicTimer` every 10 ms calls `simulator.Tick()`.
  - About 30 times a second it sends `Snapshot` (the simulator's snapshot) to all browsers through `IHubContext<SimHub>`.
  - Windows timers tick about every 15 ms; that's fine, because positions come from the clock, not from the tick count.
- **`SimHub` at `/hub/sim`:**
  - Methods `Move(device, position)`, `Home(device)`, `Stop(device)`, `HomeAll()`, all with `from = Panel`.
  - A refused command sends `Error(message)` back to the caller only.
  - `Move` and `Home` don't wait for the motor to arrive; the snapshots show the progress.
- **No login.** rx-sim is a local development tool.

**The browser side** is split so the logic can be tested without a live connection. (Plan 13 replaces `liveData.ts` and `positions.ts` with the zustand store `live/liveStore.ts`.)
- **`src/RE.UI/src/liveData.ts`:** a plain module holding what the page shows. It has no SignalR in it and doesn't read `window`, so tests run in plain Node.
  - **Snapshots:** `applySnapshot(axes, now)` writes each axis position into `positions.ts`, which the scene reads every frame. It hands out a new copy of the axes at most every 100 ms; `now` is passed in, so tests control the time.
  - **Panel data:** `subscribeAxes` / `getAxes`, for the panel (plan 08).
  - **Status:** `setConnected`, `setError` and `commandStarted`, which clears the last error. `subscribeStatus` / `getStatus` read it back.
  - **Same object:** `getAxes` and `getStatus` return the same object until something really changes, as `useSyncExternalStore` needs.
- **`src/RE.UI/src/connection.ts`:** a plain module, not a component or hook. It is the thin SignalR wiring and holds no logic.
  - **Opens once:** it builds the connection to `/hub/sim` with `withAutomaticReconnect()` and starts it when first imported. StrictMode's double start-up can't open two connections.
  - **Wiring:** it feeds `Snapshot`, `Error` and connection changes into `liveData.ts`.
  - **Exports:** it offers `move`, `home`, `stop` and `homeAll`. It passes on `liveData`'s subscribe and get pairs under the same names as today, so `Panel.tsx` and `ConnectionLabel.tsx` don't change.
- **`positions.ts`** must be safe to load in Node. Read the `?pose=` values through `globalThis.location?.search`. They apply only while there is no connection.

**A "connected / not connected" label** in a corner of the page, read with `useSyncExternalStore`.

## Step 0: clear the old code

**Server:**
- In `SimHub`, every method body becomes `throw new NotImplementedException()`.
- `SimTicker.ExecuteAsync` becomes `return Task.CompletedTask;`. A throw there would stop the app from starting, which is the wrong failure.
- Add `Microsoft.AspNetCore.SignalR.Client` to `RE.Tests`, at the same 10.0.x version as `Microsoft.AspNetCore.Mvc.Testing`.

**UI:**
- Add Vitest. Before installing, check that its supported Vite range includes Vite 8 (`pnpm view vitest peerDependencies`). Don't guess the version.
- Add a `"test": "vitest run"` script. No jsdom.
- Create `liveData.ts` with the functions above, each throwing `new Error('not implemented')`.
- Point `connection.ts` at it.

## Server tests, in order (`tests/RE.Tests/HubTests.cs`)

**Setup:**
- Each test starts the app in memory with `WebApplicationFactory<Program>`, with the real clock and short moves.
- It connects a `HubConnection` to `/hub/sim`, using `HttpMessageHandlerFactory = _ => factory.Server.CreateHandler()` and the long-polling transport. The in-memory server doesn't do WebSockets.
- **Read snapshots as raw JSON,** so the tests check the names the browser really gets, such as `lastFrom: "panel"`.
- These tests check wiring, not timing.

1. **`BrowserReceivesSnapshotsOfEveryMotor`:** a `Snapshot` with 7 axes arrives within 1 s.
2. **`MoveFromBrowserMovesTheMotor`:** `Move("plate-stage.hand-y", 5)`. Snapshots show it reach 5 within 2 s, with `lastFrom: "panel"`.
3. **`RefusedCommandSendsErrorToThatBrowserOnly`:** two browsers are connected. One sends a move to 300 and gets an `Error` containing `"position out of range"`. The other gets no `Error`.
4. **`StopFromBrowserHaltsTheMotor`:** move to 270, then `Stop` after about 200 ms. Snapshots show it not moving, short of 270.
5. **`HomeFromBrowserHomesThatMotor`:** snapshots show `plate-stage.hand-y` homed.
6. **`HomeAllFromBrowserHomesEveryMotor`:** snapshots show every axis homed.

## UI tests, in order (`src/RE.UI/src/liveData.test.ts`)

Each test loads a fresh copy of the module (`vi.resetModules()`, then import it again), so no state leaks between tests.

1. **`snapshot writes positions`:** after `applySnapshot` with one axis at 12.5, `positions` holds 12.5 for that device.
2. **`axes stay the same object within 100 ms`:**
   - Apply snapshots at times 0 and 50: `getAxes()` returns the same object.
   - Apply one at 150: it returns a new object with the new values.
3. **`status stays the same object when nothing changes`:**
   - `setConnected(true)` twice returns the same object.
   - `setConnected(false)` returns a new one.
4. **`error clears when the next command starts`:** after `setError('x')` then `commandStarted()`, the error is gone.

## Done when (the user checks)

- Run `dotnet run --project src/RE.Host` and `pnpm dev`. The page says "connected".
- **Live move:** temporarily send a move from the browser console:

  ```js
  (await import('/src/connection.ts')).move('plate-stage.hand-y', 200)
  ```

  The plate hand slides smoothly to the right.
- **The server keeps the state:** close the tab and open it again. The plate hand is still at 200.
- **Reconnect:** stop `RE.Host`. The page says "not connected", and reconnects by itself when you start it again.
- `dotnet build`, `dotnet test`, `pnpm typecheck`, `pnpm lint` and `pnpm test` pass, and each test was seen failing before its code was written.

## Not in this plan

Sliders (08), gRPC (09).
