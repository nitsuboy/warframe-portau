# Portau implementation TODO

Rules are in `.opencode/skills/portau-rules/SKILL.md`. Keep this file current.

## 0. GameKit draw support (generic, branch `feat/draws`)

- [x] Allow `RoomService.AfterStepAsync` to finish a match with no winner.
- [x] Make `FinishMatchAsync`, `ApplyRatingAsync`, `BroadcastMatchOverAsync`
      accept a nullable winner / broadcast `winner: "draw"`.
- [x] Keep 0.5 Elo and draw counters working through `AccountService`.
- [x] Widen `MatchOver.winner` in `gamekit/web/src/kit/types.ts` to include
      `'draw'`.
- [ ] Pin the `feat/draws` submodule commit in this repo (parent commit left to
      the user).

## 1. Domain (server/Portau.Domain)

- [x] Cards/deck: 52 suited + 4 Jokers, stable IDs, suits cosmetic, rank 0–12.
- [x] Shuffle, deal 4 each, random first seat, opening card (Joker redraw, no
      points).
- [x] Board of 13 slots and public hands.
- [x] 2/4/7 scoring from nearest occupied neighbours.
- [x] Play normal card on own slot; Joker on any empty slot; draw back to 4.
- [x] Joker swap: real card down, Joker to hand, 0 points, no draw.
- [x] Trades: 1 point, 4 per match, multiple per turn, fresh-card lockout.
- [x] Mulligan: free, only no playable + no swap + before trading, ends turn.
- [x] End turn when no playable card.
- [x] Timeout forfeits the turn; 10 consecutive forfeits ends as a draw.
- [x] Board full ends match; higher score wins, equal scores draw.
- [x] Deck-empty reshuffle of mulligan discards only; traded cards stay gone.
- [x] Bot: play best-scoring card, use swap/mulligan/end-turn sensibly.

## 2. Server adapter (server/Portau.Server)

- [x] Action codec: play/swap/trade/mulligan/endTurn with card IDs.
- [x] `PortauGameEngine`: alternating turn, one `GameStep` per ended turn,
      `CanAdvance` false for trades.
- [x] DTOs: board, both hands, scores, trades left, fresh flags, legal-action
      flags, active seat, deck count, forfeit count, winner/end reason.
- [x] `PortauGameModule`: per-seat state and turn-result views; never expose deck
      order.
- [x] Hub: `PlayCard`, `SwapJoker`, `TradeCard`, `Mulligan`, `EndTurn`.

## 3. Web (web/src/games/portau)

- [x] Wire types matching the DTOs.
- [x] Board with 13 labelled slots and occupied cards.
- [x] Your hand and opponent's public hand with playable/fresh/swap states.
- [x] Play by card/slot, Joker slot choice, swap, trade, mulligan, end turn.
- [x] Clock, score, trades left, pause/disconnect state.
- [x] Turn-result banner and draw-aware result screen.
- [x] Lobby copy/instructions for the real rules.
- [x] i18n keys in en/pt/zh.

## 4. Tests and verification

- [x] Domain tests: deck size/IDs, opening, scoring 2/4/7, play/draw, Joker
      swap, trades (cost/cap/fresh), mulligan gating, end turn, timeout draw,
      board-full win/draw, bot legality.
- [x] Server tests: action decoding and engine turn transitions.
- [x] `dotnet build server/Portau.slnx`, `dotnet test server/Portau.slnx`.
- [x] `cd web && npm run lint && npm run build`.
- [x] Update `web/scripts/smoke.mjs` to drive a full bot match through the DTO
      legal flags.
- [ ] Live `/health` + full bot smoke against the running API.
- [x] Update README game description and rules summary.
