import { useCallback, useEffect, useRef, useState } from 'react';
import { errorKeyForCode, useGameConnection } from '@kit/net/useGameConnection';
import type { JoinResult, MatchOver } from '@kit/types';
import type { RoomState, TurnResult } from './game/types';

const TURN_BANNER_MS = 2600;
const PENDING_FALLBACK_MS = 1600;

function deriveOver(room: RoomState): MatchOver | null {
  if (room.phase !== 'over') {
    return null;
  }

  const winner =
    room.winnerSeat === null
      ? 'draw'
      : room.winnerSeat === room.yourSeat
        ? 'you'
        : 'opponent';

  return { winner, reason: room.endReason ?? 'score' };
}

/**
 * Portau's state on top of the kit connection: the room, the last completed
 * turn, the match result and the lobby actions. The kit owns identity,
 * accounts, leaderboard and reconnects.
 */
export function usePortau() {
  const [room, setRoom] = useState<RoomState | null>(null);
  const [turn, setTurn] = useState<TurnResult | null>(null);
  const [over, setOver] = useState<MatchOver | null>(null);
  const [queued, setQueued] = useState(false);
  const [pending, setPending] = useState(false);

  const turnTimerRef = useRef<number | null>(null);
  const pendingTimerRef = useRef<number | null>(null);
  const pendingRef = useRef(false);

  const clearTurn = useCallback(() => {
    if (turnTimerRef.current !== null) {
      window.clearTimeout(turnTimerRef.current);
      turnTimerRef.current = null;
    }

    setTurn(null);
  }, []);

  const clearPending = useCallback(() => {
    if (pendingTimerRef.current !== null) {
      window.clearTimeout(pendingTimerRef.current);
      pendingTimerRef.current = null;
    }

    pendingRef.current = false;
    setPending(false);
  }, []);

  const reset = useCallback(() => {
    clearTurn();
    clearPending();
    setRoom(null);
    setOver(null);
    setQueued(false);
  }, [clearTurn, clearPending]);

  const armPending = useCallback(() => {
    pendingRef.current = true;
    setPending(true);

    if (pendingTimerRef.current !== null) {
      window.clearTimeout(pendingTimerRef.current);
    }

    // A rejected action produces no state broadcast, so the button must not
    // stay locked forever.
    pendingTimerRef.current = window.setTimeout(() => {
      pendingRef.current = false;
      setPending(false);
      pendingTimerRef.current = null;
    }, PENDING_FALLBACK_MS);
  }, []);

  const connection = useGameConnection({
    onRoomState: (payload) => {
      const next = payload as RoomState;
      clearPending();
      setRoom(next);
      setQueued(false);
      setOver((previous) =>
        next.phase === 'over' ? (previous ?? deriveOver(next)) : null,
      );

      // A new match (or leaving the table) must not show the previous turn.
      // A trade keeps the same turn number, so its banner can fade normally.
      if (next.phase !== 'playing' || next.turnNumber <= 1) {
        clearTurn();
      }
    },
    onRoundResult: (payload) => {
      clearPending();
      setTurn(payload as TurnResult);

      if (turnTimerRef.current !== null) {
        window.clearTimeout(turnTimerRef.current);
      }

      turnTimerRef.current = window.setTimeout(() => {
        setTurn(null);
        turnTimerRef.current = null;
      }, TURN_BANNER_MS);
    },
    onMatchOver: (matchOver) => {
      clearPending();
      setOver(matchOver);
    },
    onReset: reset,
  });

  const { call } = connection;

  useEffect(
    () => () => {
      if (turnTimerRef.current !== null) {
        window.clearTimeout(turnTimerRef.current);
      }

      if (pendingTimerRef.current !== null) {
        window.clearTimeout(pendingTimerRef.current);
      }
    },
    [],
  );

  const send = useCallback(
    async (method: string, ...args: unknown[]) => {
      if (pendingRef.current) {
        return;
      }

      armPending();
      await call(method, ...args);
    },
    [armPending, call],
  );

  const applyJoin = (result: JoinResult | null) => {
    if (!result) {
      return;
    }

    if (!result.ok) {
      connection.setError(errorKeyForCode(result.error));
      return;
    }

    setQueued(result.queued);
  };

  const createRoom = async () => applyJoin(await call<JoinResult>('CreateRoom'));
  const joinRoom = async (code: string) =>
    applyJoin(await call<JoinResult>('JoinRoom', code.trim().toUpperCase()));
  const quickMatch = async () => applyJoin(await call<JoinResult>('QuickMatch'));
  const playBot = async () => applyJoin(await call<JoinResult>('PlayBot'));

  const cancelQueue = async () => {
    await call('CancelQueue');
    setQueued(false);
  };

  const leave = async () => {
    await call('Leave');
    reset();
  };

  const rematch = async () => {
    await call('Rematch');
  };

  const playCard = (cardId: string, slot: number | null) => {
    void send('PlayCard', cardId, slot);
  };

  const swapJoker = (cardId: string) => {
    void send('SwapJoker', cardId);
  };

  const tradeCard = (cardId: string) => {
    void send('TradeCard', cardId);
  };

  const mulligan = () => {
    void send('Mulligan');
  };

  const endTurn = () => {
    void send('EndTurn');
  };

  return {
    status: connection.status,
    booted: connection.booted,
    account: connection.account,
    leaderboard: connection.leaderboard,
    error: connection.error,
    dismissError: connection.dismissError,
    login: connection.login,
    register: connection.register,
    logout: connection.logout,
    room,
    turn,
    over,
    queued,
    pending,
    actions: {
      createRoom,
      joinRoom,
      quickMatch,
      playBot,
      cancelQueue,
      leave,
      rematch,
      playCard,
      swapJoker,
      tradeCard,
      mulligan,
      endTurn,
    },
  };
}
