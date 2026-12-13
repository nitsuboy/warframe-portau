import { LanguageSwitcher } from '@kit/components/LanguageSwitcher';
import { BootScreen, ConnectionBanner, ErrorToast } from '@kit/components/Status';
import { Lobby } from '@game/components/Lobby';
import { ResultScreen } from '@game/components/ResultScreen';
import { Table } from '@game/components/Table';
import { TurnBanner } from '@game/components/TurnBanner';
import { WaitingRoom } from '@game/components/WaitingRoom';
import { useGameI18n } from '@game/i18n';
import { portauGame } from '@game/index';
import { usePortau } from '@game/usePortau';

export default function App() {
  const { t } = useGameI18n();
  const game = usePortau();
  const { room, turn, over } = game;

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
        ) : room.phase === 'over' ? (
          <ResultScreen
            room={room}
            over={over}
            onRematch={() => void game.actions.rematch()}
            onLeave={() => void game.actions.leave()}
          />
        ) : (
          <Table
            room={room}
            pending={game.pending}
            onPlay={game.actions.playCard}
            onSwap={game.actions.swapJoker}
            onTrade={game.actions.tradeCard}
            onMulligan={game.actions.mulligan}
            onEndTurn={game.actions.endTurn}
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

      {turn && room && <TurnBanner turn={turn} room={room} />}

      {game.status !== 'online' && (
        <ConnectionBanner status={game.status} retrying={!room} />
      )}

      {game.error && <ErrorToast message={t(game.error)} onDismiss={game.dismissError} />}
    </div>
  );
}
