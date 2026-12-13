---
name: Portau rules check
description: Check Portau rules, scoring, legal actions and end conditions. Use when changing server/Portau.Domain, server/Portau.Server or web/src/games/portau, when reviewing a Portau match, or when asked whether a Portau move is legal.
---

# Portau rules check

Portau is a two-player, open-hand card game. The server is authoritative; the
web UI only offers actions the server says are legal.

## Deck and board

- 56 cards: four suits (Suns, Moons, Blooms, Cores) of A, 2–10, J, Q, K, plus
  four unsuited Jokers. Suits are cosmetic.
- 13 slots in rank order: A, 2, 3, 4, 5, 6, 7, 8, 9, 10, J, Q, K.
- A normal card can only go on its own slot. A Joker can go on any empty slot.
- Both hands hold 4 cards and are public. Never expose the deck order.
- One opening card is placed before the first turn and scores nothing. The
  opening card is the top of the deck; if it is a Joker, put it on the bottom
  and draw again until a normal card is found.
- The first player is random.

## Scoring a placement (2 / 4 / 7)

Look left and right from the played slot to the nearest occupied slots. Jokers
on the board count as occupied cards.

| Points | Condition |
| ------ | --------- |
| 2 | Nothing occupied on at least one side (outside the occupied range). |
| 4 | Occupied on both sides, at different distances. |
| 7 | Occupied on both sides, exactly midway (equal distances). |

Distance is measured in slot steps, not card ranks in the hand. Examples:

- Occupied 2, 4, 9, K. Play A → 2; play 6 → 4 (2 from 4, 3 from 9); play J → 7
  (2 from 9, 2 from K).
- Occupied A and 5. Play 3 → 7. Play 2 → 4 (1 from A, 3 from 5).

Swapping a real card into a Joker slot scores 0. The Joker already occupying
the slot counts for later placements.

## Turn

The active player may, in any order before placing:

1. Trade cards: pay 1 point per trade, discard that hand card permanently, draw
   the top card. Maximum 4 trades per player per match. A card drawn this turn
   cannot be traded again this turn. Trades do not end the turn.
2. Place exactly one card (normal on its slot, Joker on any empty slot), score
   it, draw back to 4, and end the turn.
3. Swap: if a Joker occupies a slot and the player holds the real card for that
   slot, put the real card down, take the Joker into hand, score 0, do not draw,
   and end the turn.
4. Mulligan: only at the start of a turn, only when the player has no playable
   card and no Joker swap available. Discard the whole hand, draw 4, and end the
   turn. It costs nothing and is unlimited.
5. End turn: allowed when the player has no playable card. (Timing out also
   forfeits the turn.)

Once a trade has been made, mulligan is no longer available that turn; the
player must trade again, play, or end the turn. A Joker is tradeable.

If the deck runs out, reshuffle only the mulligan discard pile. Traded cards
are removed from the game and never come back.

## End of match

- The match ends when all 13 slots are occupied. Higher score wins; equal scores
  are a draw.
- Ten consecutive forfeited turns (timeouts) end the match as a draw.
- Leaving/disconnecting is handled by GameKit (`abandoned` / `wo`) and always
  gives the remaining seat the win.

## Review checklist

- [ ] Placements use the nearest occupied slot on each side; 2/4/7 is exact.
- [ ] Jokers score like normal cards on placement and count for later scoring.
- [ ] A normal card cannot be played onto a slot occupied by a Joker; use swap.
- [ ] Swapping scores 0, does not draw, and ends the turn.
- [ ] Trades cost 1 point, cap at 4 per player per match, never end the turn,
      and fresh cards cannot be traded that turn.
- [ ] Mulligan is free, only with no playable card and no swap available, only
      before trading, and ends the turn.
- [ ] Hands stay at 4 after a play; a play draws one card unless the board just
      filled.
- [ ] The opening card scores nothing and a Joker opening card is redrawn.
- [ ] The board ends at 13 occupied slots; ties are draws.
- [ ] GameKit's draw path accepts a null winner (0.5 Elo, draw counters).
- [ ] The opponent's hand and the board are public; the deck order is not.
