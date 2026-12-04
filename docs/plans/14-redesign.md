# 14 — Redesign: the instrument look

**Goal:** the page looks like it belongs to the RX instrument and is quick to read. Motors are easy to find, Stop looks urgent, and every state is a word you can see at a glance.

**Needs:** 11, 12, 13. Read [00-overview](00-overview.md) and [11-ui-structure](11-ui-structure.md) first.

## Where the look comes from

- **The renders** in `docs/renders/`: a white and brushed-aluminium body, the orange dots of the logo, a green power ring.
- **Colours:** the design-taste skill's "steel and orange" palette, made for hardware, with its own dark version. It matches the aluminium and the logo orange.
- **Font:** Geist for text and Geist Mono for numbers, from the same skill. They are installed as packages (`@fontsource-variable/geist`, `@fontsource-variable/geist-mono`), so the page works offline.
  - Import both packages in `main.tsx` (`import '@fontsource-variable/geist'`), so Vite handles their font files.
  - The packages may name the fonts `"Geist Variable"` and `"Geist Mono Variable"`. Read the exact names in each package's `index.css` and use them. A wrong name quietly falls back to the system font.
- **Button motion and focus:** from the same skill:
  - **Hover:** the button lifts 1 px and its colour steps a little darker.
  - **Press:** it sinks 1 px and shrinks very slightly.
  - **Timing:** 150 ms in, 120 ms out, 90 ms for the press.
  - **Focus:** a 2 px orange ring, 2 px away from the control.
- **Left out on purpose:** the skill's website parts (hero, sections, photographs, its finish check). rx-sim is a tool, not a website.

## Colours: `styles.css`

Tailwind colour tokens in an `@theme` block. Each one uses CSS `light-dark()`, so the page follows the computer's light or dark setting with no `dark:` classes.

| Token | Light | Dark | Used for |
|---|---|---|---|
| `ground` | `#eeeeeb` | `#1c1d1f` | page, top bar, panel |
| `surface` | `#e1e1dd` | `#28292b` | hover, inset boxes, the 3D view's edge |
| `ink` | `#1c1d1f` | `#eeeeeb` | text |
| `muted` | `#5c5e62` | `#969796` | labels, "last command from" |
| `line` | ink at 13% | ink at 13% | hairlines, borders |
| `action` | `#c2501b` | `#c2501b` | Go, focus ring, picked motor, moving |
| `action-ink` | `#ffffff` | `#ffffff` | text on `action` |
| `ready` | `#2f8a3e` | `#4cc061` | "homed" dot, "connected" dot |
| `danger` | `#b42318` | `#f97066` | Stop, Stop all, errors |

- Orange is the only accent. Green and red are only for status: homed / connected, and stop / error.
- State words keep the dot or border in colour and the word itself in `ink`, so the text stays readable. Stop labels are red, which reads well on both grounds.
- `styles.css` also sets Tailwind's `--font-sans` (Geist) and `--font-mono` (Geist Mono) in the same `@theme` block. That makes Geist the page font.

## The page

```
┌──────────────────────────────────────────────────────────────────────┐
│ ⠿ rx-sim   ● connected                       [Home all] [Stop all Esc] │  top bar
├───────────────────────────────────────────────┬──────────────────────┤
│                                               │ ! error (until next) │
│                                               │ Plate stage        ▾ │
│                3D view                        │  hand-x  ● homed  19.00 mm  Stop
│      (click a part to pick its motor)         │  hand-y  ● moving 134.52 mm Stop
│                                               │   ├ slider ─────────  │  picked row
│                                               │   └ [ 135 ] Go Home
│                                               │ Delidder           ▾ │
│                                               │ Liquid handler     ▾ │
└───────────────────────────────────────────────┴──────────────────────┘
```

### Top bar: `panel/TopBar.tsx` (new; replaces `ConnectionBadge.tsx`)

- **Left:**
  - The mark: a 3×3 grid of small dots, some orange and some grey, then "rx-sim". It echoes the logo without copying it.
  - The connection: a dot plus "connected" or "not connected". The dot is green when connected and grey when not.
- **Right:**
  - "Home all", a quiet button.
  - "Stop all", a red button with a small "Esc" hint. It sends Stop to every motor.
- **Delete** `panel/ConnectionBadge.tsx`.

### Motor panel: `panel/ControlPanel.tsx`, `panel/MotorRow.tsx`

- **Grouped by module,** in the order the machine lists them: Plate stage, Delidder, Liquid handler.
  - The group name comes from the start of the device name: `plate-stage` becomes "Plate stage".
  - Each group is a `<details open>` that folds.
  - The heading shows a count, e.g. "2 motors".
- **The server's error** sits at the top of the panel as a red-bordered box. It keeps today's text and `role="alert"`.
- **Every row's top line** is a real `<button aria-expanded>` that picks the row. It holds the name, the state and the position. A small red Stop sits next to it on the same line, outside that button, so one motor stops in one click. Everything else in the row sits below it, never inside the button.
- **Every row shows:**
  - the short name, e.g. `hand-y`, with the full device name as its tooltip
  - the state: a dot plus the word: moving (orange, gently pulsing), homing (orange ring), homed (green), not homed (grey ring)
  - the position, `134.52 mm`, in Geist Mono with even-width digits
  - a thin track from min to max with a marker at the position
  - "last command from: panel / re-control / none", small and muted
- **The picked row** opens up and adds:
  - the slider
  - the number box
  - Go (orange, filled)
  - Home (quiet)
- **How a row gets picked:**
  - Clicking a row picks it, and only one row is open at a time.
  - Picking a part in the 3D view also picks its row, and the panel scrolls to it.
- **Enter in the number box** sends Go. The box and Go sit in a `<form>`.
- **While not connected,** every motor button, the slider and the number box are disabled, and the values are dimmed.
- **Keep today's words:** "Home all", "Go", "Home", "Stop", "last command from", "connected", "not connected", and the state words.

### Buttons: `ui/Button.tsx`

- `variant`: `primary` (filled orange), `secondary` (quiet outline) or `danger` (red outline). Only Go is `primary`.
- Every button is 32 px high, with 8 px corners and the hover, press and focus motion above.
- Motion runs only under `motion-safe:`. Under reduced motion, buttons change colour only.
- Sliders use `accent-color` (orange); number boxes get the same focus ring.

### The mark: `ui/Mark.tsx` (new)

The dot grid plus "rx-sim". It is used by the top bar and the start screens.

### Start screens: `app/StartScreen.tsx` (new; replaces `Message` in `App.tsx`)

- **Layout:** centred on the page: the mark, then the message.
- **"Loading..."** shows a thin moving orange bar under it.
- **"Start RE.Host"** has a muted line under it: "rx-sim connects by itself once it runs". Then the command `dotnet run --project src/RE.Host` in Geist Mono.

### 3D view: `scene/`

- **Background:**
  - A soft radial gradient from `ground` in the middle to `surface` at the edges, like the studio renders.
  - The canvas stays see-through, so the gradient shows through.
- **Light:** a hemisphere light (sky white, floor grey) plus one directional light, replacing the flat ambient light.
- **Floor grid:** quiet greys that work in light and dark.
- **Picking:**
  - Clicking a part picks the nearest motor above it in the part tree, e.g. clicking the plate carrier picks `plate-stage.hand-y`.
  - Parts with no motor above them do nothing. Their click handler returns **without** `stopPropagation()`. The see-through `frame` box wraps everything, so stopping there first would block every pick.
  - Ignore a click that ends a camera drag: skip it when `event.delta > 4` (pixels moved between press and release). Otherwise every orbit that starts on the machine would pick a motor.
  - The pointer becomes a hand over a part that can be picked.
- **Highlight:**
  - The picked motor's parts glow orange: an emissive tint on their material, so their own colour still shows.
  - `PartShape`, `BoxShape` and `CylinderShape` take an optional `highlight` flag for this.
- **Part colours stay in the machine file.**

### Shared state: `live/liveStore.ts`

- **Add** `picked: string | null` and `pick(device)`. The scene and the panel can't import each other, but both read the store.
- **Read it narrowly:**
  - A part selects only "am I picked?": `useLiveStore((s) => s.picked === device)`.
  - A row selects the same for its own device.

### Commands and shortcuts

- **`live/connection.ts`:** add `stopAll()`. It sends Stop for every axis in the store's `axes`, since the server has no Stop all.
- **`app/useStopOnEscape.ts`** (new): Esc anywhere on the page calls `stopAll()`, even while typing. It's a safety key.

## Steps

1. Install the two font packages. Before installing, check their peer dependencies (`pnpm view <name> peerDependencies`).
2. Write the tokens and fonts in `styles.css`.
3. Write `ui/Button.tsx` with its variants, and `ui/Mark.tsx`.
4. Add `picked`, `pick` and `stopAll`, and the Esc hook.
5. Write the top bar, the grouped panel and the new rows; delete `ConnectionBadge.tsx`.
6. Write the start screen.
7. Do the 3D background, light, grid, picking and highlight.
8. Update `src/RE.UI/README.md` ("Where things go": `TopBar`, `Mark`, `StartScreen`, the Esc shortcut) and plan 11's Tailwind rules:
   - Colours come from the tokens in `styles.css`, which follow light and dark by themselves.
   - Don't add `dark:` classes.

There is no new logic worth a test: grouping by name and a store setter. The existing tests must stay green.

## Done when (the user checks)

- `pnpm typecheck`, `pnpm lint` and `pnpm test` pass.
- **The look:** it reads well in light and in dark.
  - The fonts load with no internet.
  - Go is the only orange button, and Stop and Stop all are red.
- **Motors:**
  - They sit in three folding groups.
  - Each row shows its state word with a coloured dot, its position and its track.
  - Clicking a row opens its controls.
  - Enter in the number box sends Go.
- **Picking:**
  - Clicking the plate carrier in 3D opens `plate-stage.hand-y` in the panel and makes the carrier glow orange.
  - Clicking the base does nothing.
  - Orbiting the camera by dragging over the machine doesn't change the open row.
- **Esc** stops a moving motor, even while the cursor is in a number box.
- **Disconnected:** stop RE.Host. The top bar says "not connected" with a grey dot, and the motor controls are disabled.
- **Start screens:**
  - "Loading..." shows its moving bar.
  - "Start RE.Host" shows the hint and the command, then loads by itself once RE.Host starts.
- **Keyboard:** Tab shows the orange focus ring on every control. Enter or Space on a row's top line opens it.
- **Stop on every row:** one click on a row's Stop stops that motor, picked or not.

## Not in this plan

- **Running a protocol file:** rx-sim runs it alone, and re-control can also start it. This is a separate plan, because it needs a protocol format, a runner in the simulator and a gRPC call.
- New part colours or shapes (plan 12 and CAD).
- Icons.
