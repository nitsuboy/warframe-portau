import { useState } from 'react';
import { useCountdown } from '@kit/game/useCountdown';
import { cardLabel, isCardPlayable, isCardSwap, rankLabel } from '../game/rules';
import type { RoomState } from '../game/types';
import { useGameI18n } from '../i18n';
import { CardFace } from './CardFace';

interface TableProps {
  room: RoomState;
  pending: boolean;
  onPlay: (cardId: string, slot: number | null) => void;
  onSwap: (cardId: string) => void;
  onTrade: (cardId: string) => void;
  onMulligan: () => void;
  onEndTurn: () => void;
  onLeave: () => void;
}

/**
 * The live table. Both hands are open; the only hidden information is the deck
 * order. A hand card is selected first, then either its board slot or one of
 * its action buttons is used.
 */
export function Table({
  room,
  pending,
  onPlay,
  onSwap,
  onTrade,
  onMulligan,
  onEndTurn,
  onLeave,
}: TableProps) {
  const { t } = useGameI18n();
  const remaining = useCountdown(room.deadlineMs, room.paused);
  const seconds = Math.ceil(remaining / 1000);

  // A selection is stamped with the turn and hand it belongs to, so a new turn
  // or a changed hand invalidates it during render: the card may have been
  // played, swapped, traded or discarded.
  const handKey = room.you.hand.map((card) => card.id).join('|');
  const selectionKey = `${room.turnNumber}|${handKey}`;
  const [selection, setSelection] = useState<{ key: string; id: string } | null>(null);
  const selectedId = selection?.key === selectionKey ? selection.id : null;

  const canAct = room.yourTurn && !pending;
  const selected = room.you.hand.find((card) => card.id === selectedId) ?? null;
  const selectedPlayable = selected !== null && isCardPlayable(selected, room.board);
  const selectedSwap = selected !== null && isCardSwap(selected, room.board);

  const legalSlots = new Set<number>();
  if (selected !== null && canAct) {
    if (selected.joker) {
      room.board.forEach((card, index) => {
        if (card === null) {
          legalSlots.add(index);
        }
      });
    } else if (selectedPlayable && selected.slot !== null) {
      legalSlots.add(selected.slot);
    }
  }

  const youName = room.you.username ?? t('game.you');
  const opponentName = room.opponent.username ?? t('game.opponent');

  let hint: string;
  if (!room.yourTurn) {
    hint = t('game.playerThinking', { name: opponentName });
  } else if (selected !== null) {
    if (selectedPlayable) {
      hint = selected.joker
        ? t('game.chooseSlot')
        : t('game.playOn', {
            card: cardLabel(selected, t('game.joker')),
            slot: rankLabel(selected.slot ?? 0),
          });
    } else if (selectedSwap) {
      hint = t('game.swapHint');
    } else {
      hint = t('game.cantPlaySelected');
    }
  } else {
    hint = room.you.hasPlayable ? t('game.mustPlay') : t('game.noPlayable');
  }

  const playSlot = (index: number) => {
    if (selected === null || !legalSlots.has(index)) {
      return;
    }

    onPlay(selected.id, selected.joker ? index : null);
    setSelection(null);
  };

  return (
    <main className="table">
      <header className="table-head">
        <div>
          <p className="eyebrow">
            {t('game.turn', { number: room.turnNumber })} ·{' '}
            {room.rated ? t('game.rated') : t('game.casual')}
          </p>
          <h1>
            {youName} vs {opponentName}
          </h1>
        </div>
        <div className="table-head-right">
          <span className={`turn-pill${room.yourTurn ? ' active' : ''}`}>
            {room.yourTurn
              ? t('game.yourTurn')
              : t('game.theirTurn', { name: opponentName })}
          </span>
          <div className={`clock${remaining < 5000 ? ' low' : ''}`} aria-live="polite">
            <span>{seconds}s</span>
          </div>
        </div>
      </header>

      <section className="scorebar">
        <article
          className={`seat-score${room.activeSeat === room.opponent.seat ? ' active' : ''}`}
        >
          <p className="eyebrow">
            {t('game.opponent')}
            {room.opponent.bot && <span className="badge">{t('game.bot')}</span>}
          </p>
          <h2>{opponentName}</h2>
          <p className="score">{room.opponent.score}</p>
          <p className="seat-meta">
            {t('game.tradesLeft', { count: room.opponent.tradesLeft })}
          </p>
        </article>

        <div className="deck-box">
          <span className="deck-pip" aria-hidden="true" />
          <span className="eyebrow">{t('game.deck', { count: room.deckCount })}</span>
        </div>

        <article
          className={`seat-score you${room.activeSeat === room.you.seat ? ' active' : ''}`}
        >
          <p className="eyebrow">
            {t('game.you')}
            {room.you.bot && <span className="badge">{t('game.bot')}</span>}
          </p>
          <h2>{youName}</h2>
          <p className="score">{room.you.score}</p>
          <p className="seat-meta">
            {t('game.tradesLeft', { count: room.you.tradesLeft })}
          </p>
        </article>
      </section>

      {room.consecutiveForfeits > 0 && (
        <p className="status warn" role="status">
          {t('game.forfeitWarning', { count: room.consecutiveForfeits })}
        </p>
      )}

      <section className="hand-strip">
        <h3>{t('game.opponentHand')}</h3>
        <div className="hand opponent-hand">
          {room.opponent.hand.map((card) => (
            <div className="hand-card" key={card.id}>
              <CardFace card={card} compact />
            </div>
          ))}
        </div>
      </section>

      <section className="board-panel">
        <div className="board-head">
          <h2>{t('game.board')}</h2>
          <span className="muted small">{t('game.boardLegend')}</span>
        </div>
        <div className="board-scroll">
          <div className="board">
            {room.board.map((card, index) => {
              const slotName = rankLabel(index);
              const legal = legalSlots.has(index);
              const label = card
                ? `${slotName}: ${cardLabel(card, t('game.joker'))}`
                : legal && selected !== null
                  ? t('game.playOn', {
                      card: cardLabel(selected, t('game.joker')),
                      slot: slotName,
                    })
                  : slotName;

              return (
                <button
                  key={slotName}
                  type="button"
                  className={`slot${card ? ' occupied' : ''}${card?.joker ? ' joker-slot' : ''}${legal ? ' legal' : ''}`}
                  disabled={!legal}
                  onClick={() => playSlot(index)}
                  aria-label={label}
                >
                  <span className="slot-rank">{slotName}</span>
                  {card ? (
                    <CardFace card={card} />
                  ) : (
                    <span className="slot-empty" aria-hidden="true">
                      {legal ? '+' : '·'}
                    </span>
                  )}
                </button>
              );
            })}
          </div>
        </div>
      </section>

      <section className="hand-strip yours">
        <div className="hand-head">
          <h3>{t('game.yourHand')}</h3>
          <span className="muted small">
            {t('game.tradesLeft', { count: room.you.tradesLeft })}
          </span>
        </div>
        <div className="hand">
          {room.you.hand.map((card) => {
            const playable = isCardPlayable(card, room.board);
            const swap = canAct && isCardSwap(card, room.board);
            const tradeable = canAct && room.you.canTrade && !card.fresh;
            const isSelected = card.id === selectedId;
            const label = cardLabel(card, t('game.joker'));

            return (
              <div className="hand-card" key={card.id}>
                <button
                  type="button"
                  className={`card-select${playable ? ' playable' : ''}${isSelected ? ' selected' : ''}`}
                  disabled={!canAct}
                  onClick={() =>
                    setSelection(isSelected ? null : { key: selectionKey, id: card.id })
                  }
                  aria-pressed={isSelected}
                  aria-label={label}
                >
                  <CardFace card={card} selected={isSelected} />
                </button>

                {(swap || tradeable) && (
                  <div className="card-actions">
                    {swap && (
                      <button
                        type="button"
                        className="chip"
                        onClick={() => onSwap(card.id)}
                      >
                        {t('game.swapJoker')}
                      </button>
                    )}
                    {tradeable && (
                      <button
                        type="button"
                        className="chip trade"
                        onClick={() => onTrade(card.id)}
                        aria-label={t('game.tradeCard', { card: label })}
                      >
                        {t('game.tradeForPoint')}
                      </button>
                    )}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      </section>

      <div className="controls">
        <p className="control-hint">{hint}</p>
        <div className="control-actions">
          {canAct && room.you.canMulligan && (
            <button type="button" className="btn ghost small" onClick={onMulligan}>
              {t('game.mulligan')}
            </button>
          )}
          {canAct && room.you.canEndTurn && (
            <button type="button" className="btn ghost small" onClick={onEndTurn}>
              {t('game.endTurn')}
            </button>
          )}
        </div>
      </div>

      {room.paused && <p className="status warn">{t('game.paused')}</p>}

      <footer className="table-foot">
        <button type="button" className="btn ghost small" onClick={onLeave}>
          {t('game.leave')}
        </button>
      </footer>
    </main>
  );
}
