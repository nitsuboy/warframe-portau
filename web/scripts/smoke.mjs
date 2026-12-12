// End-to-end smoke test: one guest plays a bot through a full Portau match.
// Start the server with a short clock first:
//
//   Guard__TurnSeconds=2 dotnet run --project server/Portau.Api
//   cd web && npm run smoke
//
// Override the endpoint with HUB_URL (defaults to the dev server).

import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';

const HUB_URL = process.env.HUB_URL ?? 'http://127.0.0.1:5000/hub';
const MIN_PICK = 1;
const MAX_PICK = 5;
const DEADLINE_MS = 30_000;

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function waitFor(connection, description, predicate) {
  const started = Date.now();
  while (Date.now() - started < DEADLINE_MS) {
    const value = predicate();
    if (value) {
      return value;
    }
    await sleep(100);
  }
  throw new Error(`Timed out waiting for ${description}`);
}

async function main() {
  let room = null;
  let round = null;
  let over = null;

  const connection = new HubConnectionBuilder()
    .withUrl(HUB_URL)
    .configureLogging(LogLevel.Error)
    .build();

  connection.on('RoomState', (payload) => {
    room = payload;
    console.log(
      `RoomState phase=${room.phase} round=${room.roundNumber} score=${room.you.score}-${room.opponent.score} picked=${room.you.picked}`,
    );
  });
  connection.on('RoundResult', (payload) => {
    round = payload;
    console.log(
      `RoundResult round=${round.roundNumber} ${round.yourPick ?? '-'} vs ${round.opponentPick ?? '-'} outcome=${round.outcome} reason=${round.reason}`,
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

  await waitFor(connection, 'a room', () => room);
  if (room.phase === 'waiting') {
    await waitFor(connection, 'the match to start', () => room.phase === 'choosing' && room);
  }

  let guard = 0;
  while (!over && guard++ < 200) {
    if (room.phase === 'choosing' && !room.you.picked) {
      const pick = MIN_PICK + Math.floor(Math.random() * (MAX_PICK - MIN_PICK + 1));
      await connection.invoke('SubmitPick', pick);
    }
    await sleep(150);
  }

  if (!over) {
    throw new Error('The match did not finish');
  }
  if (!round) {
    throw new Error('No round was ever resolved');
  }
  if (over.winner !== 'you' && over.winner !== 'opponent') {
    throw new Error(`Unexpected match result: ${JSON.stringify(over)}`);
  }

  await connection.stop();
  console.log(`OK — ${over.winner} won (${over.reason}), ${room.you.score}-${room.opponent.score}`);
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
