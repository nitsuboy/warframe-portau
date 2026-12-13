// Wire types for the Portau game module. Field names are camelCase because
// that is what ASP.NET Core SignalR's JSON protocol produces; keep them in sync
// with server/Portau.Server/PortauDtos.cs.

export type SeatName = 'A' | 'B';

export interface CardState {
  id: string;
  suit: 'suns' | 'moons' | 'blooms' | 'cores' | null;
  color: 'red' | 'blue' | null;
  rank: string | null;
  slot: number | null;
  joker: boolean;
  fresh: boolean;
}

export interface SeatState {
  seat: SeatName;
  score: number;
  hand: CardState[];
  tradesLeft: number;
  connected: boolean;
  rematchVote: boolean;
  username: string | null;
  rating: number | null;
  bot: boolean;
  hasPlayable: boolean;
  hasSwap: boolean;
  canMulligan: boolean;
  canTrade: boolean;
  canEndTurn: boolean;
}

export interface RoomState {
  phase: 'waiting' | 'playing' | 'over';
  code: string;
  turnNumber: number;
  turnSeconds: number;
  deadlineMs: number;
  paused: boolean;
  yourSeat: SeatName;
  activeSeat: SeatName;
  yourTurn: boolean;
  you: SeatState;
  opponent: SeatState;
  board: (CardState | null)[];
  deckCount: number;
  consecutiveForfeits: number;
  hasTradedThisTurn: boolean;
  winnerSeat: SeatName | null;
  endReason: string | null;
  rated: boolean;
}

export interface TurnResult {
  turnNumber: number;
  actor: 'you' | 'opponent';
  action: 'play' | 'swap' | 'mulligan' | 'endTurn' | 'timeout';
  card: CardState | null;
  slot: number | null;
  points: number;
  yourScore: number;
  opponentScore: number;
  matchWinner: 'you' | 'opponent' | 'draw' | null;
  endReason: string | null;
}
