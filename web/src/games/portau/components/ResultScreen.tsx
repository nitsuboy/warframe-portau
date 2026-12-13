import type { MatchOver } from '@kit/types';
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

  const winner =
    over?.winner ??
    (room.winnerSeat === null
      ? 'draw'
      : room.winnerSeat === room.yourSeat
        ? 'you'
        : 'opponent');

  const headline =
    winner === 'you'
      ? t('game.matchWin')
      : winner === 'opponent'
        ? t('game.matchLoss')
        : t('game.matchDraw');

  const reason = over?.reason ?? room.endReason ?? 'score';
  const endKey =
    reason === 'forfeit'
      ? 'game.endReason.forfeit'
      : reason === 'abandoned'
        ? 'game.endReason.abandoned'
        : reason === 'wo'
          ? 'game.endReason.wo'
          : 'game.endReason.score';

  return (
    <main className={`result ${winner === 'you' ? 'won' : winner === 'opponent' ? 'lost' : 'draw'}`}>
      <p className="eyebrow">
        {room.rated ? t('game.rated') : t('game.casual')} ·{' '}
        {t('game.turn', { number: room.turnNumber })}
      </p>
      <h1>{headline}</h1>
      <p className="final-score">
        {room.you.score} — {room.opponent.score}
      </p>
      <p className="muted">{t(endKey)}</p>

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
