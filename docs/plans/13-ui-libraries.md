# 13 — Libraries instead of hand-written plumbing

**Goal:** replace hand-written plumbing with well-known libraries: in the UI, the stores, loading code and throttle; on the server, the wait loops in the tests. The page works the same, with one improvement: it recovers by itself when RE.Host starts late.

**Needs:** 11. Read [00-overview](00-overview.md) first, especially "Test-first" and the UI code rules.

## Libraries

Before installing, check that each one supports React 19 (`pnpm view <name> peerDependencies`). Don't guess versions.

| Library | Replaces |
|---|---|
| `zustand` | `live/liveData.ts` (hand-written stores) and `live/positions.ts` |
| `@tanstack/react-query` | the `useState` / `useEffect` loading code for `/api/machine` in `App.tsx` |
| `es-toolkit` (`throttle`) | the hand-written 100 ms check for the panel's values |

## The live store: `live/liveStore.ts`

One zustand store, `useLiveStore`:

| State | Meaning |
|---|---|
| `connected` | the link with RE.Host is up |
| `error` | the last refused command's message, or `null` |
| `positions` | `{ [device]: number }`, updated on every snapshot. It starts from the `?pose=` URL values, read through `globalThis.location?.search` so tests run in Node |
| `axes` | the panel's copy of the axis states, updated at most every 100 ms |

| Action | Does |
|---|---|
| `applySnapshot(axes)` | Sets `positions` at once. Passes `axes` through es-toolkit's `throttle` (100 ms, leading and trailing), so the panel always ends on the latest values. |
| `setConnected(value)` | Sets `connected`. |
| `setError(message)` | Sets `error`. |
| `commandStarted()` | Clears `error`. |

**How it is read:**
- **Components** select only what they show, e.g. `useLiveStore((s) => s.connected)`. For several fields at once, use `useShallow`.
- **The 3D view** reads `useLiveStore.getState().positions` inside `useFrame` and never through the hook. That way it doesn't redraw React 30 times a second.
- **`connection.ts`** stays the thin SignalR wiring. It calls the actions through `useLiveStore.getState()` and exports only the commands (`move`, `home`, `stop`, `homeAll`).

## Loading the machine: `machine/useMachine.ts`

- **The query:** `useQuery({ queryKey: ['machine'], queryFn: fetchMachine, retry: true, retryDelay: 2000 })`.
- **`QueryClientProvider`** goes in `main.tsx`.
- **What `App` shows:**
  - "Loading..." at first
  - "Start RE.Host" once a try has failed (`failureCount > 0`)
  - the page once the machine arrives
- **No reload needed:** today a failed load gives up for good. With the retry, the page loads by itself once RE.Host starts.

## Step 0: clear the old code

- Delete `live/liveData.ts`, `live/liveData.test.ts` and `live/positions.ts`.
- Create `live/liveStore.ts` with the state above, and actions that each throw `new Error('not implemented')`.
- Point `connection.ts`, `MachineModel.tsx`, `ControlPanel.tsx`, `MotorRow.tsx` and `ConnectionBadge.tsx` at the store, so `pnpm typecheck` passes.

## Tests, in order (`live/liveStore.test.ts`)

Each test loads a fresh store (`vi.resetModules()`, then a dynamic import). Use Vitest's fake timers for the throttle.

1. **`snapshot moves positions at once`:** after `applySnapshot` with one axis at 12.5, `positions` holds 12.5 straight away.
2. **`panel axes update at most every 100 ms and end on the latest`:**
   - Apply snapshots at 0, 30 and 60 ms.
   - `axes` shows the first one at once and doesn't show the next two yet.
   - After 100 ms, it shows the 60 ms one.
3. **`pose values from the URL are the starting positions`:** with `globalThis.location` set to `{ search: '?pose=plate-stage.hand-y:200' }` before the import, `positions` starts with 200 for that device.
4. **`error clears when the next command starts`:** after `setError('x')` then `commandStarted()`, `error` is `null`.

Machine loading is wiring, so it's a manual check.

## Server: waiting in tests

`tests/RE.Tests/HubTests.cs` and `GrpcTests.cs` have hand-written "check every 20 ms until true or time runs out" loops: `WaitForSnapshot`, `WaitForError` and `WaitUntilNotMoving`. NUnit, already installed, does this itself.
- Use its delayed constraint, e.g. `Assert.That( () => IsAt( browser.Latest, HAND_Y, 5 ), Is.True.After( 2000, 20 ) )`. Check the exact form in the installed NUnit version.
- Delete the hand-written loops. Each test still checks the same thing.
- The fixed `Task.Delay` waits that let a move get going (about 200 ms) stay.

This changes how the tests wait, not what they check. It is not test-first; every test must stay green.

## Also update

- `src/RE.UI/README.md`: the "Where things go" table now names `liveStore.ts` and `useMachine.ts`.

## Done when (the user checks)

- `pnpm typecheck`, `pnpm lint` and `pnpm test` pass, and each test was seen failing first.
- The page works as before: 3D view, panel, connection badge, `?pose=`.
- **New:** open the page with RE.Host stopped. It shows "Start RE.Host". Start RE.Host and the page loads by itself, without a reload.

## Not in this plan

- Server code outside the tests: it already uses standard pieces (ASP.NET Core, SignalR, gRPC, `PeriodicTimer`, `TimeProvider`).
- The SignalR first-start retry loop in `connection.ts` stays, because SignalR's automatic reconnect doesn't cover the first start.
