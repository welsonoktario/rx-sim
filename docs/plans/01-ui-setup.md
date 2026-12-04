# 01 — UI project setup

**Goal:** the user's Vite project in `src/RE.UI/` is tidied and shows a blank 3D scene you can turn with the mouse.

**Needs:** nothing. Read [00-overview](00-overview.md) first.

**Starting point** (in `src/RE.UI/`, already moved there by the user):
- Vite 8, React 19 with the React Compiler (`@rolldown/plugin-babel` + `reactCompilerPreset` in `vite.config.ts`)
- TypeScript 7, oxlint (`.oxlintrc.json`), pnpm
- git set up at the top of `D:\RX\rx-sim`, with no commits yet

Keep all of that. Don't swap tools.

## Build

1. **Reinstall:** the app was moved together with its `node_modules/`, and pnpm's links don't survive a move. Delete `src/RE.UI/node_modules/`, then run `pnpm install` in `src/RE.UI/`.
   - Rename the package in `package.json` from `rx-sim` to `re-ui`.
2. **Remove the template demo:**
   - Delete `src/App.css`, `src/assets/`, `public/icons.svg`.
   - Empty `src/index.css` down to a full-window page: no margin, `#root` 100% high.
3. **Packages:**
   - Add `three`, `@react-three/fiber`, `@react-three/drei`, `@microsoft/signalr`; dev: `@types/three`.
   - The test runner (Vitest) comes in plan 07, with the first logic worth testing.
4. **`package.json`:** add a `typecheck` script, `tsc -b`.
5. **`vite.config.ts`:** keep the React Compiler setup. Add a dev proxy:
   - `/api` → `http://localhost:5080`
   - `/hub` → `http://localhost:5080`, with WebSocket forwarding turned on
6. **`src/App.tsx`:** a full-window R3F `<Canvas>` with:
   - a light
   - drei `OrbitControls`
   - a drei `Grid` on the floor
   - a camera in front, looking at the origin (units are mm, so set the camera's far distance to about 5000)
7. **`src/RE.UI/README.md`:** replace the template text with how to run `pnpm install`, `pnpm dev`, `pnpm typecheck` and `pnpm lint`.

## Done when (the user checks)

- In `src/RE.UI/`: `pnpm dev`. http://localhost:5173 shows a grid you can turn and zoom.
- `pnpm typecheck` and `pnpm lint` pass.

## Not in this plan

The .NET server (02), machine data (03).
