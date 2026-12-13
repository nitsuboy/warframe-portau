// End-to-end smoke test: one guest plays a bot through a full Portau match.
// Start the server with a short clock first:
//
//   Guard__TurnSeconds=2 dotnet run --project server/Portau.Api
//   cd web && npm run smoke
//
// Override the endpoint with HUB_URL (defaults to the dev server).

import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';

const HUB_URL = process.env.HUB_URL ?? 'http://127.0.0.1:5000/hub';
const MATCH_LIMIT_MS = 180_000;
const POLL_MS = 100;

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function waitFor(description, predicate, timeoutMs = 30_000) {
  const started = Date.now();
  while (Date.now() - started < timeoutMs) {
    const value = predicate();
    if (value) {
      return value;
    }
    await sleep(POLL_MS);
  }
  throw new Error(`Timed out waiting for ${description}`);
}

function choosePlay(room) {
  for (const card of room.you.hand) {
    if (card.joker) {
      const slot = room.board.findIndex((entry) => entry === null);
      if (slot >= 0) {
        return { cardId: card.id, slot };
      }
    } else if (card.slot !== null && room.board[card.slot] === null) {
      return { cardId: card.id, slot: card.slot };
    }
  }
  return null;
}

function chooseSwap(room) {
  return room.you.hand.find(
    (card) => !card.joker && card.slot !== null && room.board[card.slot]?.joker,
  );
}

function chooseTrade(room) {
  return room.you.hand.find((card) => !card.fresh);
}

async function main() {
  let room = null;
  let stateSeq = 0;
  let turnResults = 0;
  let over = null;

  const connection = new HubConnectionBuilder()
    .withUrl(HUB_URL)
    .configureLogging(LogLevel.Error)
    .build();

  connection.on('RoomState', (payload) => {
    room = payload;
    stateSeq++;
    console.log(
      `RoomState turn=${room.turnNumber} phase=${room.phase} active=${room.activeSeat} yourTurn=${room.yourTurn} score=${room.you.score}-${room.opponent.score} deck=${room.deckCount}`,
    );
  });
  connection.on('RoundResult', (payload) => {
    turnResults++;
    const card = payload.card ? (payload.card.joker ? 'Joker' : `${payload.card.rank}${payload.card.suit}`) : '-';
    console.log(
      `RoundResult turn=${payload.turnNumber} ${payload.actor} ${payload.action} card=${card} slot=${payload.slot ?? '-'} points=${payload.points} score=${payload.yourScore}-${payload.opponentScore}`,
    );
  });
  connection.on('MatchOver', (payload) => {
    over = payload;
  });

  await connection.start();
  const hello = await connection.invoke('Hello', null, null);
  if (!hello?.playerId || !hello?.sessionToken) {
    throw new Error('Hello did not return a guest identity');
  }

  const join = await connection.invoke('PlayBot');
  if (!join?.ok) {
    throw new Error(`PlayBot failed: ${join?.error ?? 'unknown'}`);
  }

  await waitFor('a playing room', () => room?.phase === 'playing' && room);

  /**
   * Send one action and wait for the state broadcast that follows it. Trades
   * keep the same turn number but still rebroadcast, so a sequence counter is
   * the reliable signal.
   */
  const act = async (method, ...args) => {
    const before = stateSeq;
    await connection.invoke(method, ...args);
    await waitFor(`the state after ${method}`, () => stateSeq > before || over);
  };

  const started = Date.now();
  while (!over && Date.now() - started < MATCH_LIMIT_MS) {
    if (room?.phase === 'playing' && room.yourTurn && !room.paused) {
      if (room.you.hasPlayable) {
        const play = choosePlay(room);
        if (play) {
          await act('PlayCard', play.cardId, play.slot);
          continue;
        }
      }

      if (room.you.hasSwap) {
        const card = chooseSwap(room);
        if (card) {
          await act('SwapJoker', card.id);
          continue;
        }
      }

      if (room.you.canMulligan) {
        await act('Mulligan');
        continue;
      }

      if (room.you.canTrade) {
        const card = chooseTrade(room);
        if (card) {
          await act('TradeCard', card.id);
          continue;
        }
      }

      if (room.you.canEndTurn) {
        await act('EndTurn');
        continue;
      }
    }

    await sleep(POLL_MS);
  }

  if (!over) {
    throw new Error('The match did not finish');
  }
  if (turnResults === 0) {
    throw new Error('No turn was ever resolved');
  }
  if (!['you', 'opponent', 'draw'].includes(over.winner)) {
    throw new Error(`Unexpected match result: ${JSON.stringify(over)}`);
  }

  await connection.stop();
  console.log(
    `OK — ${over.winner} (${over.reason}), ${room.you.score}-${room.opponent.score} after ${turnResults} turns`,
  );
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
