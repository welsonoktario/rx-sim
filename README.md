# rx-sim

A web-based 3D simulator of the RX plate washer (re-control's "Cuscus").
The server runs the motors; the browser shows them; re-control can talk to it over gRPC.

## Layout

```
RE.Simulator.slnx     the .NET solution
machine/cuscus.json   the instrument as data
proto/rxsim.proto     the gRPC link with re-control (rx-sim owns it)
src/RE.Engine/        machine file, motion math, simulator. No web code
src/RE.Host/          ASP.NET Core: web API, SignalR for the browser, gRPC for re-control
src/RE.UI/            React app: 3D view and control panel
tests/RE.Tests/       NUnit tests
docs/plans/           the build plans
```

## Run

```
dotnet run --project src/RE.Host
```

Then, in `src/RE.UI/`:

```
pnpm dev
```

The server listens on http://localhost:5080 (API and SignalR) and http://localhost:50061 (gRPC).
The UI runs on http://localhost:5173 and forwards `/api` and `/hub` to the server.

See `docs/plans/` for the plans.
