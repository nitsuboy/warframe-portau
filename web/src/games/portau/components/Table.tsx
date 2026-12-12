import { useCountdown } from '@kit/game/useCountdown';
import { PICKS, PortauRules } from '../game/rules';
import type { RoomState, SeatState } from '../game/types';
import { useGameI18n } from '../i18n';

interface TableProps {
  room: RoomState;
  pendingPick: number | null;
  overlayVisible: boolean;
  onPick: (value: number) => void;
  onLeave: () => void;
}

function SeatCard({
  seat,
  opponent,
}: {
  seat: SeatState;
  opponent: boolean;
}) {
  const { t } = useGameI18n();
  const name = seat.username ?? (opponent ? t('game.opponent') : t('game.you'));

  return (
    <article className={`seat-card${opponent ? ' opponent' : ''}`}>
      <header>
        <span className="eyebrow">{opponent ? t('game.opponent') : t('game.you')}</span>
        <h2>{name}</h2>
        {seat.bot && <span className="badge">BOT</span>}
      </header>
      <p className="score">{seat.score}</p>
      <p className={`status ${seat.picked ? 'ready' : ''}`}>
        {seat.picked
          ? t('game.picked')
          : opponent
            ? t('game.waitingOpponent')
            : t('game.pickPrompt')}
      </p>
      {!seat.connected && <p className="status warn">{t('game.paused')}</p>}
    </article>
  );
}

export function Table({ room, pendingPick, overlayVisible, onPick, onLeave }: TableProps) {
  const { t } = useGameI18n();
  const remaining = useCountdown(room.deadlineMs, room.paused);
  const locked = room.you.picked || pendingPick !== null || room.phase !== 'choosing';
  const seconds = Math.ceil(remaining / 1000);

  return (
    <main className="table">
      <header className="table-head">
        <div>
          <p className="eyebrow">
            {t('game.round', { number: room.roundNumber })} ·{' '}
            {room.rated ? t('game.rated') : t('game.casual')}
          </p>
          <h1>{room.you.username ?? t('game.you')} vs {room.opponent.username ?? t('game.opponent')}</h1>
        </div>
        <div className={`clock${remaining < 5000 ? ' low' : ''}`} aria-live="polite">
          <span>{seconds}s</span>
        </div>
      </header>

      <section className="seats">
        <SeatCard seat={room.you} opponent={false} />
        <div className="versus" aria-hidden="true">
          <span>{t('game.round', { number: room.roundNumber })}</span>
          <strong>{room.you.score} — {room.opponent.score}</strong>
        </div>
        <SeatCard seat={room.opponent} opponent />
      </section>

      <section className={`pick-panel${overlayVisible ? ' dimmed' : ''}`}>
        <h2>{room.you.picked ? t('game.waitingOpponent') : t('game.pickPrompt')}</h2>
        <p className="muted">{t('game.pickHint', { rounds: PortauRules.RoundsToWin })}</p>
        <div className="pick-grid">
          {PICKS.map((value) => (
            <button
              key={value}
              type="button"
              className={`pick${pendingPick === value ? ' pending' : ''}${room.you.picked ? ' locked' : ''}`}
              disabled={locked}
              onClick={() => onPick(value)}
              aria-label={t('game.pick', { value })}
            >
              {value}
            </button>
          ))}
        </div>
        {room.paused && <p className="status warn">{t('game.paused')}</p>}
      </section>

      <footer className="table-foot">
        <button type="button" className="btn ghost small" onClick={onLeave}>
          {t('game.leave')}
        </button>
      </footer>
    </main>
  );
}
