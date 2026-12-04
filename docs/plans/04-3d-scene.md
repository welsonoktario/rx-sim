# 04 — 3D scene

**Goal:** the browser shows the whole machine as boxes at its home position, laid out like the user's sketch.

**Needs:** 01 (UI) and 03 (`/api/machine`). Read [00-overview](00-overview.md) first.

## Build

All in `src/RE.UI/src/`.

**`types.ts`:** TypeScript types for what `/api/machine` returns (machine, part, axis, visual). Write them by hand; they are small.

**`App.tsx`:**
- Fetches `/api/machine` once and shows "loading" until it arrives.
- If the server isn't running, shows a clear message: "Start RE.Host".

**`Scene.tsx`:**
- Build a tree of three.js groups from the parts (`parent` and `at`).
- **Drawing each part:**
  - A part with `visual.box` draws a box. A part with `visual.model` loads the GLB with drei `useGLTF`, inside `<Suspense>`.
  - Plan 12 adds `visual.cylinder` and a part's fixed `tilt`.
  - When CAD arrives, adding a model is a data edit only.
- **The frame box is see-through** (wireframe or about 10% opacity), so the inside stays visible.
- **The scene root turns the machine frame (Z up) into three.js (Y up),** in this one place only. The default camera looks from the front.
- **Motors:** each moving part's group is offset by `direction × value`, with the value read from `positions.ts` inside `useFrame` and applied through a ref.

**`positions.ts`:** a plain module holding `{ [device]: number }`. (Plan 13 moves this into the zustand store `live/liveStore.ts`.)
- **Quick check without the simulator:** when the module loads, it reads `?pose=plate-stage.hand-y:200,liquid-handler.main-head-z:50` from the URL. This lets the user check every motor's direction before the live link exists.
- **Read it only inside `useFrame`,** never while a component draws. This keeps the React Compiler's caching correct.

## Done when (the user checks)

- **With `RE.Host` and `pnpm dev` running, looking from the front:**
  - the delidder on the left
  - the plate strip running left to right
  - the LH head over the right part, with the cleaning station under it
  - the trough area back-left and the dispenser module back-middle
  - the plate carrier under the delidder
- **`?pose=plate-stage.hand-y:200`:** the plate moves right, toward the LH head.
- **`?pose=liquid-handler.main-head-z:50`:** the head moves down, and the dispensers and the single aspirator column go with it.
- **`?pose=liquid-handler.dispenser-head-z1:29`:** only dispenser 1 sticks out further down.
- **`?pose=plate-stage.hand-x:20`:** the plate moves front or back. Write down which way; it settles the "check" mark in the machine file.
- **Dispenser count:** set `"dispensers"` to 6 and restart `RE.Host`; 6 dispensers show after a page reload.
- `pnpm typecheck` and `pnpm lint` pass.

## Not in this plan

Live positions from the simulator, sliders.
