import type { RoundResult } from '../game/types';
import { useGameI18n } from '../i18n';

export function RoundOverlay({ round }: { round: RoundResult }) {
  const { t } = useGameI18n();
  const headline =
    round.outcome === 'win'
      ? t('game.roundWin')
      : round.outcome === 'lose'
        ? t('game.roundLoss')
        : t('game.roundDraw');

  return (
    <div className={`round-overlay ${round.outcome}`} role="status">
      <div className="round-card">
        <p className="eyebrow">{t('game.round', { number: round.roundNumber })}</p>
        <div className="reveal">
          <span className="pick-value you">{round.yourPick ?? '—'}</span>
          <span className="reveal-sep">vs</span>
          <span className="pick-value them">{round.opponentPick ?? '—'}</span>
        </div>
        <h2>{headline}</h2>
        <p className="muted">
          {round.yourScore} — {round.opponentScore}
          {round.reason === 'timeout' && ` · ${t('game.timeout')}`}
        </p>
        {round.matchWinner && (
          <p className={`match-note ${round.matchWinner}`}>
            {round.matchWinner === 'you' ? t('game.matchWin') : t('game.matchLoss')}
          </p>
        )}
      </div>
    </div>
  );
}
