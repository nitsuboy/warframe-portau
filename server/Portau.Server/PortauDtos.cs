namespace Portau.Server;

/// <summary>
/// Wire shapes for the two per-seat events. Keep the field names stable: the
/// web client mirrors them in <c>web/src/games/portau/game/types.ts</c>.
/// </summary>
public sealed record PortauSeatDto(
    string Seat,
    int Score,
    bool Picked,
    bool Connected,
    bool RematchVote,
    string? Username,
    int? Rating,
    bool Bot);

public sealed record PortauRoomStateDto(
    string Phase,
    string Code,
    int RoundNumber,
    int TurnSeconds,
    int DeadlineMs,
    bool Paused,
    string YourSeat,
    PortauSeatDto You,
    PortauSeatDto Opponent,
    string? WinnerSeat,
    string? EndReason,
    bool Rated);

public sealed record PortauRoundDto(
    int RoundNumber,
    int? YourPick,
    int? OpponentPick,
    string Outcome,
    int YourScore,
    int OpponentScore,
    string Reason,
    string? MatchWinner);
