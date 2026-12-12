// Shared constants that mirror server/Portau.Domain/PortauRules.cs. The server
// stays authoritative; these only drive the UI.
export const PortauRules = {
  MinPick: 1,
  MaxPick: 5,
  RoundsToWin: 3,
} as const;

export const PICKS = Array.from(
  { length: PortauRules.MaxPick - PortauRules.MinPick + 1 },
  (_, index) => PortauRules.MinPick + index,
);
