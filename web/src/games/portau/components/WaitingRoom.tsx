import { useGameI18n } from '../i18n';
import type { RoomState } from '../game/types';

export function WaitingRoom({ room, onLeave }: { room: RoomState; onLeave: () => void }) {
  const { t } = useGameI18n();

  return (
    <main className="waiting">
      <span className="spinner large" aria-hidden="true" />
      <h1>{t('game.waitingRival')}</h1>
      <p className="muted">{t('game.shareCode')}</p>
      <p className="room-code">{room.code}</p>
      <button type="button" className="btn ghost" onClick={onLeave}>
        {t('game.leave')}
      </button>
    </main>
  );
}
