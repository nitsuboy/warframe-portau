import { cardLabel, rankLabel } from '../game/rules';
import type { RoomState, TurnResult } from '../game/types';
import { useGameI18n } from '../i18n';
import { CardFace } from './CardFace';

interface TurnBannerProps {
  turn: TurnResult;
  room: RoomState;
}

/** A short, non-blocking summary of the last completed turn. */
export function TurnBanner({ turn, room }: TurnBannerProps) {
  const { t } = useGameI18n();
  const you = turn.actor === 'you';
  const name = you
    ? (room.you.username ?? t('game.you'))
    : (room.opponent.username ?? t('game.opponent'));
  const card = turn.card ? cardLabel(turn.card, t('game.joker')) : '';
  const slot = turn.slot !== null ? rankLabel(turn.slot) : '';

  let message: string;

  switch (turn.action) {
    case 'play':
      message = you
        ? t('game.turnPlay.you', { card, slot, points: turn.points })
        : t('game.turnPlay.them', { name, card, slot, points: turn.points });
      break;
    case 'swap':
      message = you
        ? t('game.turnSwap.you', { card, slot })
        : t('game.turnSwap.them', { name, card, slot });
      break;
    case 'mulligan':
      message = you ? t('game.turnMulligan.you') : t('game.turnMulligan.them', { name });
      break;
    case 'endTurn':
      message = you ? t('game.turnEnd.you') : t('game.turnEnd.them', { name });
      break;
    case 'timeout':
      message = you ? t('game.turnTimeout.you') : t('game.turnTimeout.them', { name });
      break;
  }

  return (
    <div className={`turn-banner ${turn.actor}`} role="status" aria-live="polite">
      {turn.card && (turn.action === 'play' || turn.action === 'swap') && (
        <CardFace card={turn.card} compact />
      )}
      <span className="turn-banner-text">{message}</span>
      <span className="turn-banner-score">
        {turn.yourScore} — {turn.opponentScore}
      </span>
    </div>
  );
}
