# 08 — Control panel

**Goal:** a side panel to drive every motor by hand.

**Needs:** 07. Read [00-overview](00-overview.md) first.

## Build

**`src/RE.UI/src/Panel.tsx`:**
- **One row per motor:**
  - the device name and its current position (2 decimals, mm)
  - a slider over `min…max` with a matching number box
  - a **Go** button, which sends the move; moving the slider alone sends nothing
  - **Home** and **Stop** buttons
  - "last command from: panel / re-control"
  - a moving or homed word, never only a colour
- **Above the rows:** a **Home all** button.
- **Errors** from the server (e.g. "position out of range") show near the top until the next command.
- **Live values** (plan 13 moves these into the zustand store; the panel selects `axes` from it):
  - `liveData.ts` (plan 07, passed on through `connection.ts`) offers a `subscribeAxes` / `getAxes` pair. It hands out a new copy of the axes about 10 times a second, and the same object in between.
  - The panel reads it with `useSyncExternalStore`, so it redraws about 10 times a second.
  - The 3D scene keeps reading every frame on its own.
- **The rows** come from the machine the page already loaded, so they match the 3D scene.
- **Basic accessibility:** every control has a label, keyboard focus is visible, and buttons are at least 26 px high.

## Done when (the user checks)

- Every moving motor has a row. Set `dispensers` to 6 and restart `RE.Host`. After a page reload, 4 more dispenser rows appear.
- Set plate hand Y to 250 and press Go. The plate slides. Press Stop half way and it stops there.
- Type 300 for plate hand Y. The panel shows "position out of range" and nothing moves.
- Home all brings every motor back to 0.
- `pnpm typecheck` and `pnpm lint` pass.

## Not in this plan

gRPC, re-control.
