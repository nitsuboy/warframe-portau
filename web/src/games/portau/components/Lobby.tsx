import { useState } from 'react';
import type { FormEvent } from 'react';
import { AccountPanel } from '@kit/components/AccountPanel';
import type { AccountView, LeaderboardRow } from '@kit/types';
import { useGameI18n } from '../i18n';

interface LobbyProps {
  queued: boolean;
  disabled: boolean;
  account: AccountView | null;
  leaderboard: LeaderboardRow[];
  onLogin: (username: string, password: string) => Promise<boolean>;
  onRegister: (username: string, password: string) => Promise<boolean>;
  onLogout: () => Promise<void>;
  onCreate: () => void;
  onQuickMatch: () => void;
  onPlayBot: () => void;
  onCancelQueue: () => void;
  onJoin: (code: string) => void;
}

const RULE_KEYS = [
  'game.rule.play',
  'game.rule.score',
  'game.rule.trade',
  'game.rule.mulligan',
  'game.rule.joker',
  'game.rule.end',
] as const;

export function Lobby({
  queued,
  disabled,
  account,
  leaderboard,
  onLogin,
  onRegister,
  onLogout,
  onCreate,
  onQuickMatch,
  onPlayBot,
  onCancelQueue,
  onJoin,
}: LobbyProps) {
  const { t } = useGameI18n();
  const [code, setCode] = useState('');

  const submitJoin = (event: FormEvent) => {
    event.preventDefault();
    const trimmed = code.trim().toUpperCase();
    if (trimmed.length !== 6) {
      return;
    }
    onJoin(trimmed);
    setCode('');
  };

  return (
    <main className="lobby">
      <div className="lobby-grid">
        <section className="hero">
          <p className="eyebrow">{t('game.rated')} · {t('game.casual')}</p>
          <h1>{t('game.title')}</h1>
          <p className="tagline">{t('game.tagline')}</p>
          <p className="muted">{t('game.rulesShort')}</p>
        </section>
        <section className="panel play-panel">
          {queued ? (
            <div className="queue">
              <span className="spinner large" aria-hidden="true" />
              <h2>{t('game.queued')}</h2>
              <button type="button" className="btn ghost" onClick={onCancelQueue}>
                {t('game.cancelQueue')}
              </button>
            </div>
          ) : (
            <>
              <h2>{t('game.quickMatch')}</h2>
              <div className="play-actions">
                <button
                  type="button"
                  className="btn gold"
                  disabled={disabled}
                  onClick={onQuickMatch}
                >
                  {t('game.quickMatch')}
                </button>
                <button
                  type="button"
                  className="btn"
                  disabled={disabled}
                  onClick={onCreate}
                >
                  {t('game.createRoom')}
                </button>
                <button
                  type="button"
                  className="btn"
                  disabled={disabled}
                  onClick={onPlayBot}
                >
                  {t('game.playBot')}
                </button>
              </div>

              <form className="join-form" onSubmit={submitJoin}>
                <input
                  value={code}
                  onChange={(event) => setCode(event.target.value.toUpperCase())}
                  placeholder={t('game.joinPlaceholder')}
                  maxLength={6}
                  spellCheck={false}
                  autoComplete="off"
                  aria-label={t('game.joinPlaceholder')}
                />
                <button
                  type="submit"
                  className="btn ghost"
                  disabled={disabled || code.trim().length !== 6}
                >
                  {t('game.joinRoom')}
                </button>
              </form>
            </>
          )}
        </section>

        <AccountPanel
          account={account}
          leaderboard={leaderboard}
          onLogin={async (username, password) => {
            await onLogin(username, password);
          }}
          onRegister={async (username, password) => {
            await onRegister(username, password);
          }}
          onLogout={onLogout}
        />
        <section className="panel rules-panel">
          <h2>{t('game.rulesTitle')}</h2>
          <ul className="rules-list">
            {RULE_KEYS.map((key) => (
              <li key={key}>{t(key)}</li>
            ))}
          </ul>
        </section>
      </div>

    </main>
  );
}
