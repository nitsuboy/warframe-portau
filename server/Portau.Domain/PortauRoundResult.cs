using GameKit.Domain;

namespace Portau.Domain;

/// <summary>
/// One resolved round. Null picks mean the seat did not act before the clock
/// expired. The scores are the totals after this round.
/// </summary>
public sealed record PortauRoundResult(
    int RoundNumber,
    int? PickA,
    int? PickB,
    Seat? RoundWinner,
    int ScoreA,
    int ScoreB,
    Seat? MatchWinner,
    bool MatchOver)
{
    public int ScoreFor(Seat seat) => seat == Seat.A ? ScoreA : ScoreB;
}
