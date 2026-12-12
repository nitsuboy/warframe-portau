// Wire types for the Portau game module. Field names are camelCase because
// that is what ASP.NET Core SignalR's JSON protocol produces; keep them in sync
// with server/Portau.Server/PortauDtos.cs.

export type SeatName = 'A' | 'B';

export interface SeatState {
  seat: SeatName;
  score: number;
  picked: boolean;
  connected: boolean;
  rematchVote: boolean;
  username: string | null;
  rating: number | null;
  bot: boolean;
}

export interface RoomState {
  phase: 'waiting' | 'choosing' | 'over';
  code: string;
  roundNumber: number;
  turnSeconds: number;
  deadlineMs: number;
  paused: boolean;
  yourSeat: SeatName;
  you: SeatState;
  opponent: SeatState;
  winnerSeat: SeatName | null;
  endReason: string | null;
  rated: boolean;
}

export interface RoundResult {
  roundNumber: number;
  yourPick: number | null;
  opponentPick: number | null;
  outcome: 'win' | 'lose' | 'draw';
  yourScore: number;
  opponentScore: number;
  reason: 'reveal' | 'timeout';
  matchWinner: 'you' | 'opponent' | null;
}
