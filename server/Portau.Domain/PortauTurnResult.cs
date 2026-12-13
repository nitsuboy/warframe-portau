using GameKit.Domain;

namespace Portau.Domain;

public enum PortauTurnAction
{
    Play = 0,
    Swap = 1,
    Mulligan = 2,
    EndTurn = 3,
    Timeout = 4,
}

/// <summary>
/// One completed turn. Trades do not produce a turn result because they never
/// end the turn; their effect is visible in the next state broadcast.
/// </summary>
public sealed record PortauTurnResult(
    Seat Actor,
    PortauTurnAction Action,
    PortauCard? Card,
    int? Slot,
    int Points,
    int ScoreA,
    int ScoreB,
    bool MatchOver,
    Seat? Winner,
    int TurnNumber)
{
    public int ScoreFor(Seat seat) => seat == Seat.A ? ScoreA : ScoreB;
}
