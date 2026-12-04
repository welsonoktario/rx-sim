# 02 — Server setup

**Goal:** an empty .NET solution that builds, runs, and answers the UI through the dev proxy.

**Needs:** nothing; it can run alongside 01. Read [00-overview](00-overview.md) first.

**Read first:**
- `D:\RX\re-control\Directory.Build.props`, `global.json`, `.editorconfig`
- `D:\RX\re-control\test\Directory.Build.props`, for the test packages re-control uses

## Build

**At the top of `D:\RX\rx-sim`:**
- **`global.json`:** the same as re-control's (`10.0.0`, `latestMinor`).
- **`Directory.Build.props`:** `net10.0`, nullable on, invariant globalization. Copy re-control's and change the description to "RX Simulator".
- **`.editorconfig`:** copy re-control's, so C# looks the same in both repos.
- **`.gitignore`:** `bin/`, `obj/`, `*.user`, `.vs/`, `TestResults/`. The UI keeps its own `.gitignore` inside `src/RE.UI/`.
- **`RE.Simulator.slnx`:** contains the three projects below.

**Projects:**

| Project | Type | Holds now |
|---|---|---|
| `src/RE.Engine/` | class library | nothing yet (plans 03, 05, 06 fill it) |
| `src/RE.Host/` | ASP.NET Core (`Microsoft.NET.Sdk.Web`) | `Program.cs` with `GET /api/health` → `"ok"`; references `RE.Engine` |
| `tests/RE.Tests/` | NUnit test project | references `RE.Engine` and `RE.Host`; one trivial test |

- **`RE.Host`, `appsettings.json`:** two Kestrel endpoints.
  - `http://localhost:5080` for the API and SignalR (HTTP/1.1)
  - `http://localhost:50061` for gRPC (HTTP/2 only; plain HTTP/2 can't share a port with HTTP/1.1)
- **`RE.Host`, `Program.cs`:** add `public partial class Program;` at the end, so tests can start the app in memory later.
- **`RE.Tests` packages:**
  - `NUnit`, `NUnit3TestAdapter`, `Microsoft.NET.Test.Sdk`, `Shouldly`
  - `Microsoft.Extensions.TimeProvider.Testing`
  - `Microsoft.AspNetCore.Mvc.Testing`
  - Use the same versions as re-control's `test/Directory.Build.props` where they overlap.
- **`README.md` at the top:**
  - What rx-sim is, in two lines.
  - The layout from the overview.
  - How to run: `dotnet run --project src/RE.Host`, then `pnpm dev` in `src/RE.UI/`.
  - Point to `docs/plans/`.

## Done when (the user checks)

- `dotnet build` and `dotnet test` pass.
- `dotnet run --project src/RE.Host` says it is listening on 5080 and 50061.
- With the UI dev server also running (plan 01), http://localhost:5173/api/health shows `ok`.

## Not in this plan

The machine file, simulator, SignalR, gRPC.
