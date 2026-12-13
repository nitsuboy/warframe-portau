export const gameEn = {
  'game.title': 'Portau',
  'game.tagline':
    "Warframe's first original card game: open hands, wild Jokers and the perfect 7-point gap.",
  'game.rulesShort':
    'Thirteen ranked slots, four open cards each. Score 2, 4 or 7 by position, pay points to trade, and take the pot when the board fills.',
  'game.rulesTitle': 'How to play',
  'game.rule.play':
    'A normal card goes on its own A–K slot. A Joker goes on any empty slot.',
  'game.rule.score':
    '2 points outside the occupied range, 4 between unequal distances, 7 exactly in the middle.',
  'game.rule.trade':
    'Pay 1 point to swap a hand card for the top card. Four trades per match.',
  'game.rule.mulligan':
    'With no playable card, discard your hand and draw four.',
  'game.rule.joker':
    'Holding the real card for a Joker slot? Spend your turn to take the Joker.',
  'game.rule.end':
    'The board has 13 slots. Highest score wins; equal scores are a draw.',

  'game.quickMatch': 'Quick match',
  'game.createRoom': 'Create room',
  'game.playBot': 'Play a bot',
  'game.joinRoom': 'Join',
  'game.joinPlaceholder': 'Room code',
  'game.queued': 'Looking for a rival…',
  'game.cancelQueue': 'Cancel',

  'game.waitingRival': 'Waiting for a rival…',
  'game.shareCode': 'Share this room code',
  'game.leave': 'Leave',

  'game.rated': 'Ranked',
  'game.casual': 'Casual',
  'game.turn': 'Turn {number}',
  'game.yourTurn': 'Your turn',
  'game.theirTurn': '{name} is thinking…',
  'game.deck': 'Deck {count}',
  'game.score': 'Score',
  'game.tradesLeft': '{count} trades left',
  'game.you': 'You',
  'game.opponent': 'Rival',
  'game.bot': 'BOT',
  'game.paused': 'Paused while a player reconnects…',

  'game.board': 'Board',
  'game.boardLegend': '2 outside · 4 unequal · 7 middle',
  'game.yourHand': 'Your hand',
  'game.opponentHand': 'Rival hand',
  'game.selectCard': 'Select a card.',
  'game.playOn': 'Play {card} on {slot}',
  'game.chooseSlot': 'Choose an empty slot for the Joker.',
  'game.swapJoker': 'Take the Joker',
  'game.swapHint': 'You can take the Joker with the matching real card (0 points).',
  'game.tradeForPoint': 'Trade for 1 point',
  'game.tradeCard': 'Trade {card} for 1 point',
  'game.mulligan': 'Discard hand & draw 4',
  'game.endTurn': 'End turn',
  'game.mustPlay': 'You have a playable card — place one.',
  'game.noPlayable': 'No playable card. Trade, mulligan, or end your turn.',
  'game.cantPlaySelected': 'That card cannot be played now.',
  'game.fresh': 'New',
  'game.joker': 'Joker',

  'game.turnPlay.you': 'You played {card} on {slot} — +{points} points.',
  'game.turnPlay.them': '{name} played {card} on {slot} — +{points} points.',
  'game.turnSwap.you': 'You swapped {card} in for the Joker on {slot}.',
  'game.turnSwap.them': '{name} swapped {card} in for the Joker on {slot}.',
  'game.turnMulligan.you': 'You discarded your hand and drew four.',
  'game.turnMulligan.them': '{name} discarded their hand and drew four.',
  'game.turnEnd.you': 'You ended your turn.',
  'game.turnEnd.them': '{name} ended their turn.',
  'game.turnTimeout.you': 'Your time ran out — turn forfeited.',
  'game.turnTimeout.them': "{name}'s time ran out — turn forfeited.",
  'game.forfeitWarning':
    '{count}/10 turns forfeited in a row. Ten in a row ends in a draw.',

  'game.matchWin': 'You win the duel.',
  'game.matchLoss': 'Your rival wins the duel.',
  'game.matchDraw': 'The duel is a draw.',
  'game.endReason.score': 'The board filled. Highest score wins.',
  'game.endReason.forfeit': 'Ten turns were forfeited in a row.',
  'game.endReason.abandoned': 'Your rival left the field.',
  'game.endReason.wo': 'Your rival disconnected.',
  'game.rematch': 'Rematch',
  'game.rematchWaiting': 'Waiting for your rival…',
  'game.timeout': 'The clock ran out.',
  'game.waitingOpponent': 'Waiting for your rival…',
  'game.opponentThinking': 'Your rival is thinking…',
  'game.playerThinking': '{name} is thinking…',
} as const;

export type GameTranslationKey = keyof typeof gameEn;
