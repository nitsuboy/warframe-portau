# Portau

A new turn-based duelling game built on [GameKit](https://github.com/nitsuboy/gamekit).
GameKit owns the shared half — rooms, matchmaking, clocks, reconnects, bots,
accounts, Elo, the SignalR transport and the React connection shell — and this
repository supplies only Portau's rules and views.

**Portau** is Warframe's first original card game, dealt at the Portau tables of
the Lastbloom Lounge in Fornax, in the Tau system. The deck holds 56 cards: Suns
and Moons in red, Blooms and Cores in blue, each suit running Ace to King, plus
four unsuited Jokers. Its court cards are members of the Seven with their faces
crudely crossed out — Tuvul as King, Nitokh as Queen, Tormis as Jack and Ballas
as the Joker.

The table is 13 slots in rank order, A through K. Both players hold four cards
face up, so only the deck order is hidden. A normal card plays on its own slot;
a Joker plays on any empty slot and still counts as occupied for later scoring.
A placement scores by where it lands among occupied slots — 2 points outside the
occupied range, 4 between two occupied slots at unequal distances, 7 when the
gap splits exactly in half. Before placing, a player may pay 1 point to trade a
hand card for the top of the deck, four times per match; a player holding
nothing playable may discard the whole hand and draw four for free. Later,
whoever holds the real card may spend a turn claiming the Joker off the board,
scoring nothing for the swap. When all 13 slots are filled, the higher score
takes the pot — 36 points beats 31 in the best possible match.

The full rules checklist lives in
[`.opencode/skills/portau-rules/SKILL.md`](.opencode/skills/portau-rules/SKILL.md).

## Layout

```
gamekit/                     GameKit submodule (framework, do not edit in place)
server/
  Portau.Domain/             Pure rules; no clocks, I/O or sockets
  Portau.Server/             IGameEngine adapter, DTOs, IGameModule, hub
  Portau.Api/                Composition root: DI, config, SQLite, SignalR host
  Portau.Domain.Tests/       Fast rules tests
  Portau.Server.Tests/       Action codec and engine-transition tests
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
# Server (also builds the GameKit projects). Use a .NET install that includes
# the ASP.NET Core shared runtime: Portau.Api and Portau.Server.Tests need it.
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

## Deploy

Two pieces: the static client on GitHub Pages, the SignalR server plus SQLite
in Docker on a VPS behind Caddy and DuckDNS. Pages only serves files, so the
client must be built with `VITE_HUB_URL` pointing at the VPS.

### Backend (VPS, Docker Compose)

```bash
git clone --recurse-submodules <this-repo>
cd warframe-portau
cp .env.example .env      # set DOMAIN and PAGES_HOST
./deploy.sh               # pull, build, restart, wait for /health
```

`deploy.sh` wraps `docker compose` for a repeatable release: `git pull --ff-only`
plus submodule update, `docker compose build`, `up -d --remove-orphans`, then it
polls the container healthcheck for up to 180s and probes
`https://$DOMAIN/health`. Flags: `--no-pull`, `--no-build`, `--allow-dirty`
(tolerate local changes during pull), `--dry-run`. Without the exec bit, run
`bash deploy.sh`.

Prerequisites:

- DuckDNS A record for `DOMAIN` pointing at the VPS, ports 80 and 443 open.
  Caddy gets the certificate over HTTP-01; no DuckDNS token is involved.
- `PAGES_HOST` must be the Pages origin only, e.g. `owner.github.io`.
- SQLite is a single file in the `portau-data` volume. Run one replica: two
  containers on the same file will corrupt it.

Services: `api` (`server/Portau.Api/Dockerfile`, no published port), `web`
(nginx serving the built client, internal only) and `caddy` (public 80/443).
Caddy routes `/hub*` and `/health` to the API and everything else to nginx.

### Frontend (GitHub Pages)

1. Repository settings → Pages → Source: **GitHub Actions**.
2. Repository variables → `VITE_HUB_URL=https://<DOMAIN>/hub`.
3. Push to `main`; `.github/workflows/pages.yml` lints, builds and deploys.

The workflow checks out submodules because the client imports `@kit` from
`gamekit/web`. `base: './'` in `web/vite.config.ts` makes project pages
subpaths work without extra config.

### Changing the domain

Update `DOMAIN` (and `PAGES_HOST` if the Pages origin changed) in `.env`,
then `docker compose up -d` to restart Caddy and the API with the new CORS
origins. Pages only needs a rebuild if `VITE_HUB_URL` changed.

## Where to change the game

| Concern | File |
| ------- | ---- |
| Rules and win condition | `server/Portau.Domain/PortauRules.cs`, `PortauMatch.cs` |
| Scoring | `server/Portau.Domain/Scoring.cs` |
| Cards and deck | `server/Portau.Domain/Card.cs`, `Deck.cs` |
| Bot behaviour | `server/Portau.Domain/PortauBot.cs` |
| Action JSON | `server/Portau.Server/PortauGameActions.cs` |
| Per-seat state / turn DTOs | `server/Portau.Server/PortauDtos.cs`, `PortauGameModule.cs` |
| Hub action methods | `server/Portau.Server/PortauHub.cs` |
| Wire types | `web/src/games/portau/game/types.ts` |
| Client state and actions | `web/src/games/portau/usePortau.ts` |
| Table, lobby, result views | `web/src/games/portau/components/` |
| Game strings | `web/src/games/portau/i18n/` |

Portau's server code must stay behind GameKit's two seams: implement
`IGameEngine` (pure rules) and `IGameModule` (per-seat projections), and derive
the hub from `GameHubBase<PortauHub>`. Both hands and the board are public by
design; never expose the deck order through `StateView`.

GameKit's draw support lives on the `feat/draws` branch: a match may finish
with no winner, `MatchOver.winner` is `"draw"`, and both accounts receive 0.5
Elo. Build the submodule on that branch until it is merged upstream.

## Upgrade GameKit

```bash
git -C gamekit fetch
git -C gamekit checkout <commit-or-tag>
git add gamekit
```
