import { useCallback, useEffect, useRef, useState } from 'react';
import { errorKeyForCode, useGameConnection } from '@kit/net/useGameConnection';
import type { JoinResult, MatchOver } from '@kit/types';
import type { RoomState, RoundResult } from './game/types';

const ROUND_OVERLAY_MS = 2400;

function deriveOver(room: RoomState): MatchOver | null {
  if (room.phase !== 'over' || !room.winnerSeat) {
    return null;
  }

  return {
    winner: room.winnerSeat === room.yourSeat ? 'you' : 'opponent',
    reason: room.endReason ?? 'score',
  };
}

/**
 * Portau's state on top of the kit connection: the room, the last resolved
 * round, the match result and the lobby actions. The kit owns identity,
 * accounts, leaderboard and reconnects.
 */
export function usePortau() {
  const [room, setRoom] = useState<RoomState | null>(null);
  const [round, setRound] = useState<RoundResult | null>(null);
  const [over, setOver] = useState<MatchOver | null>(null);
  const [queued, setQueued] = useState(false);
  const roundTimerRef = useRef<number | null>(null);

  const reset = useCallback(() => {
    if (roundTimerRef.current !== null) {
      window.clearTimeout(roundTimerRef.current);
      roundTimerRef.current = null;
    }

    setRoom(null);
    setRound(null);
    setOver(null);
    setQueued(false);
  }, []);

  const connection = useGameConnection({
    onRoomState: (payload) => {
      const next = payload as RoomState;
      setRoom(next);
      setQueued(false);
      setOver((previous) =>
        next.phase === 'over' ? (previous ?? deriveOver(next)) : null,
      );
    },
    onRoundResult: (payload) => {
      setRound(payload as RoundResult);
      if (roundTimerRef.current !== null) {
        window.clearTimeout(roundTimerRef.current);
      }
      roundTimerRef.current = window.setTimeout(() => {
        setRound(null);
        roundTimerRef.current = null;
      }, ROUND_OVERLAY_MS);
    },
    onMatchOver: (matchOver) => setOver(matchOver),
    onReset: reset,
  });

  useEffect(
    () => () => {
      if (roundTimerRef.current !== null) {
        window.clearTimeout(roundTimerRef.current);
      }
    },
    [],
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

  const createRoom = async () => applyJoin(await connection.call<JoinResult>('CreateRoom'));
  const joinRoom = async (code: string) =>
    applyJoin(await connection.call<JoinResult>('JoinRoom', code.trim().toUpperCase()));
  const quickMatch = async () => applyJoin(await connection.call<JoinResult>('QuickMatch'));
  const playBot = async () => applyJoin(await connection.call<JoinResult>('PlayBot'));

  const cancelQueue = async () => {
    await connection.call('CancelQueue');
    setQueued(false);
  };

  const leave = async () => {
    await connection.call('Leave');
    reset();
  };

  const rematch = async () => {
    await connection.call('Rematch');
  };

  const pick = async (value: number) => {
    await connection.call('SubmitPick', value);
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
    round,
    over,
    queued,
    actions: { createRoom, joinRoom, quickMatch, playBot, cancelQueue, leave, rematch, pick },
  };
}
