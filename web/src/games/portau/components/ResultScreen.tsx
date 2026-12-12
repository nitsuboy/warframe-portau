import type { MatchOver } from '@kit/types';
import { PortauRules } from '../game/rules';
import type { RoomState } from '../game/types';
import { useGameI18n } from '../i18n';

interface ResultScreenProps {
  room: RoomState;
  over: MatchOver | null;
  onRematch: () => void;
  onLeave: () => void;
}

export function ResultScreen({ room, over, onRematch, onLeave }: ResultScreenProps) {
  const { t } = useGameI18n();
  const won = over?.winner === 'you';
  const endKey =
    over?.reason === 'abandoned'
      ? 'game.endReason.abandoned'
      : over?.reason === 'wo'
        ? 'game.endReason.wo'
        : 'game.endReason.score';

  return (
    <main className={`result ${won ? 'won' : 'lost'}`}>
      <p className="eyebrow">
        {room.rated ? t('game.rated') : t('game.casual')} · {t('game.round', { number: room.roundNumber })}
      </p>
      <h1>{won ? t('game.matchWin') : t('game.matchLoss')}</h1>
      <p className="final-score">
        {room.you.score} — {room.opponent.score}
      </p>
      <p className="muted">{t(endKey, { rounds: PortauRules.RoundsToWin })}</p>

      {over?.ratingDelta != null && (
        <p className={`rating-delta ${over.ratingDelta >= 0 ? 'up' : 'down'}`}>
          {over.ratingDelta >= 0 ? '+' : ''}
          {over.ratingDelta} · {over.newRating}
        </p>
      )}

      <div className="result-actions">
        <button
          type="button"
          className="btn gold"
          onClick={onRematch}
          disabled={room.you.rematchVote}
        >
          {room.you.rematchVote ? t('game.rematchWaiting') : t('game.rematch')}
        </button>
        <button type="button" className="btn ghost" onClick={onLeave}>
          {t('game.leave')}
        </button>
      </div>
    </main>
  );
}
