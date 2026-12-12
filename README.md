# Portau

A new turn-based duelling game built on [GameKit](https://github.com/nitsuboy/gamekit).
GameKit owns the shared half — rooms, matchmaking, clocks, reconnects, bots,
accounts, Elo, the SignalR transport and the React connection shell — and this
repository supplies only Portau's rules and views.

The rules in `server/Portau.Domain` and `web/src/games/portau` are a **buildable
placeholder**: both seats secretly pick 1–5, the higher pick wins the round, and
the first seat to three rounds takes the match. Replace them with the real game.

## Layout

```
gamekit/                     GameKit submodule (framework, do not edit in place)
server/
  Portau.Domain/             Pure rules; no clocks, I/O or sockets
  Portau.Server/             IGameEngine adapter, DTOs, IGameModule, hub
  Portau.Api/                Composition root: DI, config, SQLite, SignalR host
  Portau.Domain.Tests/       Fast rules tests
web/
  src/games/portau/          Game module: types, hook, i18n, components
  src/App.tsx, main.tsx      Composition root selecting this game
  src/index.css              Game shell styling
```

The web split is a source-folder split, not npm workspaces:

- `@kit/*` → `gamekit/web/src/kit/*`
- `@game/*` → `web/src/games/portau/*`

Both aliases are declared in `web/tsconfig.app.json` and `web/vite.config.ts`.
Vite pins React, React DOM and SignalR to the app's single `web/node_modules`
copy because the kit lives outside `web/`.

GameKit's guide for the server/web contracts is
[`gamekit/docs/adding-a-game.md`](gamekit/docs/adding-a-game.md).

## Get the submodule

```bash
git clone --recurse-submodules <this-repo>
# or, after a normal clone:
git submodule update --init --recursive
```

## Build and test

```bash
# Server (also builds the GameKit projects)
dotnet build server/Portau.slnx
dotnet test server/Portau.slnx

# Web
cd web
npm install
npm run lint
npm run build

# End-to-end (server must be running with a short clock)
# Guard__TurnSeconds=2 dotnet run --project server/Portau.Api
npm run smoke
```

## Run locally

```bash
# Terminal 1 — game server on http://127.0.0.1:5000
dotnet run --project server/Portau.Api

# Terminal 2 — web client on http://localhost:5173
cd web
npm install
npm run dev
```

Vite proxies `/hub` to `http://127.0.0.1:5000`. For a deployed server set
`VITE_HUB_URL=https://your-host.example/hub` at build time.

SQLite lives in `server/data/portau.db` by default; override it with
`ConnectionStrings__Portau` or change `Storage:DataDirectory`.

## Where to change the game

| Concern | File |
| ------- | ---- |
| Rules and win condition | `server/Portau.Domain/PortauRules.cs`, `PortauMatch.cs` |
| Bot behaviour | `server/Portau.Domain/PortauBot.cs` |
| Action JSON | `server/Portau.Server/PortauGameActions.cs` |
| Per-seat state / round DTOs | `server/Portau.Server/PortauDtos.cs`, `PortauGameModule.cs` |
| Hub action methods | `server/Portau.Server/PortauHub.cs` |
| Wire types | `web/src/games/portau/game/types.ts` |
| Client state and actions | `web/src/games/portau/usePortau.ts` |
| Table, lobby, result views | `web/src/games/portau/components/` |
| Game strings | `web/src/games/portau/i18n/` |

Portau's server code must stay behind GameKit's two seams: implement
`IGameEngine` (pure rules) and `IGameModule` (per-seat projections), and derive
the hub from `GameHubBase<PortauHub>`. Do not leak the opponent's pending pick
through `StateView` — hidden information stays hidden there.

## Upgrade GameKit

```bash
git -C gamekit fetch
git -C gamekit checkout <commit-or-tag>
git add gamekit
```
