import { useState } from 'react';
import { LanguageSwitcher } from '@kit/components/LanguageSwitcher';
import { BootScreen, ConnectionBanner, ErrorToast } from '@kit/components/Status';
import { Lobby } from '@game/components/Lobby';
import { ResultScreen } from '@game/components/ResultScreen';
import { RoundOverlay } from '@game/components/RoundOverlay';
import { Table } from '@game/components/Table';
import { WaitingRoom } from '@game/components/WaitingRoom';
import { useGameI18n } from '@game/i18n';
import { portauGame } from '@game/index';
import { usePortau } from '@game/usePortau';

export default function App() {
  const { t } = useGameI18n();
  const game = usePortau();
  const [pendingPick, setPendingPick] = useState<number | null>(null);
  const { room } = game;

  // The pick only counts while the current room is still accepting one, so a
  // stale value from the previous round can never lock the next table.
  const activePendingPick =
    room && room.phase === 'choosing' && !room.you.picked ? pendingPick : null;

  const handlePick = (value: number) => {
    if (!room || room.you.picked || activePendingPick !== null || room.phase !== 'choosing') {
      return;
    }

    setPendingPick(value);
    void game.actions.pick(value);
  };

  if (!game.booted) {
    return (
      <div className="app-shell">
        <div className="ambient" aria-hidden="true" />
        <BootScreen
          title={portauGame.title}
          status={game.status}
          onRetry={() => window.location.reload()}
        />
      </div>
    );
  }

  return (
    <div className="app-shell">
      <div className="ambient" aria-hidden="true" />

      <header className="topbar">
        <span className="brand">{t('game.title')}</span>
        <LanguageSwitcher />
      </header>

      {room ? (
        room.phase === 'waiting' ? (
          <WaitingRoom room={room} onLeave={() => void game.actions.leave()} />
        ) : room.phase === 'over' && !game.round ? (
          <ResultScreen
            room={room}
            over={game.over}
            onRematch={() => void game.actions.rematch()}
            onLeave={() => void game.actions.leave()}
          />
        ) : (
          <Table
            room={room}
            pendingPick={activePendingPick}
            overlayVisible={game.round !== null}
            onPick={handlePick}
            onLeave={() => void game.actions.leave()}
          />
        )
      ) : (
        <Lobby
          queued={game.queued}
          disabled={game.status !== 'online'}
          account={game.account}
          leaderboard={game.leaderboard}
          onLogin={game.login}
          onRegister={game.register}
          onLogout={game.logout}
          onCreate={() => void game.actions.createRoom()}
          onQuickMatch={() => void game.actions.quickMatch()}
          onPlayBot={() => void game.actions.playBot()}
          onCancelQueue={() => void game.actions.cancelQueue()}
          onJoin={(code) => void game.actions.joinRoom(code)}
        />
      )}

      {game.round && room && room.phase !== 'waiting' && <RoundOverlay round={game.round} />}

      {game.status !== 'online' && (
        <ConnectionBanner status={game.status} retrying={!room} />
      )}

      {game.error && <ErrorToast message={t(game.error)} onDismiss={game.dismissError} />}
    </div>
  );
}
