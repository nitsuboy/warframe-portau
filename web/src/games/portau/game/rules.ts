import type { CardState } from './types';

// Shared constants that mirror server/Portau.Domain/PortauRules.cs. The server
// stays authoritative; these only drive the UI.
export const PortauRules = {
  SlotCount: 13,
  HandSize: 4,
  TradeCost: 1,
  MaxTradesPerMatch: 4,
  ForfeitDrawLimit: 10,
} as const;

export const RANK_LABELS = [
  'A',
  '2',
  '3',
  '4',
  '5',
  '6',
  '7',
  '8',
  '9',
  '10',
  'J',
  'Q',
  'K',
] as const;

// Sigil glyphs instead of playing-card pips: suits are cosmetic on the wire.
export const SUIT_GLYPHS = {
  suns: '☉',
  moons: '☾',
  blooms: '❋',
  cores: '⬢',
} as const;

export function rankLabel(slot: number): string {
  return RANK_LABELS[slot] ?? '?';
}

export function cardLabel(card: CardState, jokerLabel = 'Joker'): string {
  if (card.joker) {
    return jokerLabel;
  }

  const suit = card.suit ? SUIT_GLYPHS[card.suit] : '';
  return `${card.rank ?? '?'}${suit}`;
}

export function isCardPlayable(card: CardState, board: (CardState | null)[]): boolean {
  return card.joker ? board.some((slot) => slot === null) : card.slot !== null && board[card.slot] === null;
}

export function isCardSwap(card: CardState, board: (CardState | null)[]): boolean {
  return !card.joker && card.slot !== null && board[card.slot]?.joker === true;
}
