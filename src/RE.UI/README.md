# RE.UI

Browser app of rx-sim: 3D view and control panel. It needs `RE.Host` running on port 5080.

```
pnpm install     # install packages
pnpm dev         # start at http://localhost:5173
pnpm typecheck   # check types
pnpm lint        # check code style and folder import rules
pnpm test        # run tests
```

Quick pose check without the simulator: `http://localhost:5173/?pose=plate-stage.hand-y:200`

## Where things go

Folders are by feature. Across folders import with `@/`, inside a folder with `./`. No `index.ts` files.

| Folder | Holds | May import from |
|---|---|---|
| `app` | page layout, `StartScreen` (loading / start RE.Host), the Esc shortcut (`useStopOnEscape`: Esc stops every motor) | everything |
| `machine` | the instrument as the server describes it; `useMachine.ts` loads it | nothing in `src` |
| `live` | the link with RE.Host; `liveStore.ts` is the one zustand store; no components | nothing in `src` |
| `scene` | everything 3D; no buttons or inputs | `machine`, `live` |
| `panel` | `TopBar`, the control panel and motor rows | `machine`, `live`, `ui` |
| `ui` | small shared page pieces, e.g. `Button` and `Mark` | nothing in `src` |

`scene` and `panel` never import each other. `pnpm lint` enforces this table.

### Adding later

| Adding | Goes in |
|---|---|
| a new shape | a new file in `scene/shapes/`, plus one line in `PartShape` |
| a new axis kind (turn) | `MachineModel.tsx`, where a moving part follows its position |
| a panel for a new device | a new row component in `panel/`; its live data goes in `live/` |
| moving plates and lids | a new `scene/world/` folder |
| a new message from the hub | `live/connection.ts` and `live/liveStore.ts` |
| a new server endpoint | a TanStack Query hook in the folder that owns the data |
| a page piece used in 2 or more places | `ui/` |
| a job that is neither 3D nor panel | its own top-level folder, under the same import table |
