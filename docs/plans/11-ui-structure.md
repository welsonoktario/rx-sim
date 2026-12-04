# 11 — UI project structure

**Goal:** organise `src/RE.UI` so it stays easy to find things and easy to grow:
- more shapes (plan 12)
- turning axes (stage 2)
- CAD models (stage 3)
- valves, pumps and sensors (stage 4)
- moving plates and lids (stage 5)

Styling moves to Tailwind. The app must look and work the same afterwards; only where the code lives and how it is styled change.

**Needs:** 08. Read [00-overview](00-overview.md) first, especially the UI code rules.

## The idea

**Folders by feature, not by file kind.** There is no `components/`, `hooks/` or `utils/` folder. Each folder owns one job: the 3D view, the control panel, the live link, or the machine description. A change to one job happens in one folder.

```
src/RE.UI/src/
  main.tsx              starts React, loads styles.css
  styles.css            Tailwind, plus the full-window page
  app/
    App.tsx             page layout: 3D view on the left, panel on the right; loading and error screens
  machine/              the instrument, as the server describes it
    types.ts            Machine, Part, Axis, Visual (what /api/machine returns)
    fetchMachine.ts     loads /api/machine
    useMachine.ts       TanStack Query hook: loads the machine, retries every 2 s (plan 13)
  live/                 the live link with RE.Host; no React components here
    connection.ts       SignalR wiring and the move / home / stop commands
    liveStore.ts        the zustand store: connection, errors, positions, panel values (+ liveStore.test.ts, plan 13)
    types.ts            AxisState and Status (what the hub sends)
  scene/                everything 3D; no buttons or inputs here
    Viewport.tsx        canvas, camera, lights, grid, mouse controls
    MachineModel.tsx    the part tree; moving parts follow the live store's positions
    machineFrame.ts     machine directions → three.js directions
    shapes/
      PartShape.tsx     picks the right shape for a part's visual
      BoxShape.tsx
      ModelShape.tsx    loads a GLB
  panel/                the control panel and other page controls
    ControlPanel.tsx    Home all, the error line, one row per motor
    MotorRow.tsx        one motor's slider, number box, Go / Home / Stop
    ConnectionBadge.tsx the "connected / not connected" label
  ui/                   small shared page pieces, e.g. Button.tsx
```

**Which folder may use which.** This keeps the 3D side and the page side apart:

| Folder | May import from |
|---|---|
| `app` | everything |
| `scene` | `machine`, `live` |
| `panel` | `machine`, `live`, `ui` |
| `live`, `machine`, `ui` | nothing else in `src` |

`scene` and `panel` never import each other. If they need to share something, it belongs in `live` or `machine`.

## Rules

- **Imports:**
  - Across folders, use the `@/` shortcut, e.g. `@/live/connection`.
  - Inside a folder, use `./`.
  - No `index.ts` files that re-export a folder; import the file itself.
    - They slow Vite's dev server and hot reload as folders grow, and they make import loops easy.
    - The import table already guards the folder boundaries.
    - If a folder ever needs a public face, give `live/` or `machine/` an index, plus a lint rule against reaching past it.
- **Names and files:**
  - Components are `PascalCase.tsx`, with one exported component per file. Small private helpers may share the file.
  - Other modules are `camelCase.ts`.
  - Use named exports only; `App` becomes `export function App`.
- **Tests** sit next to the file they test, as `name.test.ts`.
- **State:** live data in the zustand store `live/liveStore.ts`; server data through TanStack Query hooks (plan 13). A component selects only what it shows.
- **The 3D rules in the overview still hold:** positions are read in `useFrame` through refs; the connection lives in a plain module.
- **Adding something later:**

  | Adding | Goes in |
  |---|---|
  | a new shape (cylinder, plan 12) | a new file in `scene/shapes/`, plus one line in `PartShape` |
  | a new axis kind (turn, stage 2) | `MachineModel.tsx`, where a moving part follows its position |
  | a panel for a new device (valves, stage 4) | a new row component in `panel/`; its live data goes in `live/` |
  | moving plates and lids (stage 5) | a new `scene/world/` folder |
  | a new message from the hub | `live/connection.ts` and `live/liveStore.ts` |
| a new server endpoint | a TanStack Query hook in the folder that owns the data |
  | a page piece used in 2 or more places | `ui/` |
  | a job that is neither 3D nor panel (e.g. a run timeline) | its own top-level folder, under the same import table |

## Tailwind

- **Install:** Tailwind v4 with its Vite plugin (`@tailwindcss/vite`). Before installing, check that its supported Vite range includes Vite 8; don't guess the version.
- **`styles.css`** holds only `@import "tailwindcss";` and the full-window page (`#root` 100% high, no margin). The old hand-written classes in `index.css` go away.
- **Style with classes in the components:**
  - No `@apply`.
  - A set of classes repeated in 2 or more places becomes a small component in `ui/`, e.g. `Button`.
- **Light and dark:** the page follows the system setting. Colours come from the tokens in `styles.css` (plan 14), which switch by themselves; don't add `dark:` classes.
- **Keep the accessibility basics:**
  - every control keeps its label
  - focus is visible (`focus-visible:` ring)
  - buttons are at least 26 px high
- **3D colours** stay in the machine file. Tailwind styles the page only.

## Build

1. **Tailwind:**
   - Add Tailwind and the Vite plugin.
   - Rename `index.css` to `styles.css`, keeping only what's listed above.
2. **The `@/` shortcut:** a `resolve.alias` in `vite.config.ts` and the matching `paths` in `tsconfig.app.json`. Vitest uses the Vite config, so tests pick it up too.
3. **Move the code into the folders above.** Split what is mixed today:
   - **`types.ts`:** the machine types go to `machine/types.ts`; `AxisState` and the status type go to `live/types.ts`.
   - **`App.tsx`:**
     - The canvas set-up goes to `scene/Viewport.tsx`.
     - Fetching goes to `machine/fetchMachine.ts`.
     - `App` keeps the layout and the loading and error screens.
   - **`Scene.tsx`:**
     - The part tree goes to `scene/MachineModel.tsx`.
     - The direction matrix goes to `scene/machineFrame.ts`.
     - Box and GLB drawing go to `scene/shapes/`.
   - **`Panel.tsx`:** split into `panel/ControlPanel.tsx` and `panel/MotorRow.tsx`.
   - **`ConnectionLabel.tsx`:** becomes `panel/ConnectionBadge.tsx`.
4. **Restyle** the panel, the badge and the loading screens with Tailwind. Add `ui/Button.tsx` for the buttons repeated across the panel.
5. **Make the lint check enforce the import table:**
   - In `.oxlintrc.json`, add `overrides` with `no-restricted-imports` for `scene`, `panel`, `live`, `machine` and `ui`.
   - To prove it works, add one bad import (e.g. from `scene` into `panel`) and see `pnpm lint` fail. Then remove it.
6. **README:** add a short "Where things go" section with the folder list and the "Adding later" table.

**Not test-first:** this plan moves code without changing what it does, so it adds no tests. The 4 existing tests move with `liveData.ts` and must stay green. (Plan 13 later replaces `liveData.ts` with the zustand store.)

## Done when (the user checks)

- `pnpm typecheck`, `pnpm lint` and `pnpm test` pass.
- `pnpm dev` with `RE.Host` running:
  - The 3D view, the panel, the connection badge and `?pose=` all work as before.
  - The panel looks tidy in both light and dark system settings.
  - Focus is visible when you tab through it.
- `src/RE.UI/src` holds only `main.tsx`, `styles.css` and the folders above.

## Not in this plan

- New features.
- The cylinder shape and tilt (plan 12).
- Any server change.
