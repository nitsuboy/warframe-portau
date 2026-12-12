using GameKit.Domain;

namespace Portau.Domain;

/// <summary>
/// Pure rules state for one match. Holds the pending picks, the score and the
/// winner; knows nothing about clocks, rooms, sockets or bots.
/// </summary>
public sealed class PortauMatch
{
    private readonly int?[] _picks = new int?[2];

    public int RoundNumber { get; private set; } = 1;

    public int ScoreA { get; private set; }

    public int ScoreB { get; private set; }

    public Seat? Winner { get; private set; }

    public bool IsOver => Winner is not null;

    public int ScoreFor(Seat seat) => seat == Seat.A ? ScoreA : ScoreB;

    public int? PickOf(Seat seat) => _picks[(int)seat];

    public bool HasPicked(Seat seat) => PickOf(seat) is not null;

    public bool CanResolve => HasPicked(Seat.A) && HasPicked(Seat.B);

    /// <summary>Records one seat's pick. Returns false with an error code when invalid.</summary>
    public bool TryPick(Seat seat, int pick, out string? error)
    {
        if (IsOver)
        {
            error = "match_over";
            return false;
        }

        if (!PortauRules.IsValidPick(pick))
        {
            error = "invalid_pick";
            return false;
        }

        if (HasPicked(seat))
        {
            error = "already_picked";
            return false;
        }

        _picks[(int)seat] = pick;
        error = null;
        return true;
    }

    /// <summary>Resolves the round once both seats have picked.</summary>
    public PortauRoundResult Resolve()
    {
        if (!CanResolve)
        {
            throw new InvalidOperationException("Both seats must pick before resolving.");
        }

        return ResolveCore();
    }

    /// <summary>
    /// Resolves the round because the clock expired. A seat that did not pick
    /// scores nothing; if neither seat picked the round is simply replayed.
    /// </summary>
    public PortauRoundResult ResolveTimeout() => ResolveCore();

    private PortauRoundResult ResolveCore()
    {
        if (IsOver)
        {
            throw new InvalidOperationException("The match is already over.");
        }

        var round = RoundNumber;
        var pickA = _picks[(int)Seat.A];
        var pickB = _picks[(int)Seat.B];
        var roundWinner = ResolveWinner(pickA, pickB);

        if (roundWinner == Seat.A)
        {
            ScoreA++;
        }
        else if (roundWinner == Seat.B)
        {
            ScoreB++;
        }

        var matchWinner = roundWinner is { } winner
            && ScoreFor(winner) >= PortauRules.RoundsToWin
                ? winner
                : (Seat?)null;

        Winner = matchWinner;
        _picks[(int)Seat.A] = null;
        _picks[(int)Seat.B] = null;

        if (!IsOver)
        {
            RoundNumber++;
        }

        return new PortauRoundResult(
            round,
            pickA,
            pickB,
            roundWinner,
            ScoreA,
            ScoreB,
            matchWinner,
            IsOver);
    }

    private static Seat? ResolveWinner(int? pickA, int? pickB) => (pickA, pickB) switch
    {
        ({ } a, { } b) when a > b => Seat.A,
        ({ } a, { } b) when b > a => Seat.B,
        ({ } a, null) => Seat.A,
        (null, { } b) => Seat.B,
        _ => null,
    };
}
