namespace Portau.Server;

/// <summary>
/// Wire shapes for Portau. Field names are camelCase on the wire and mirrored
/// in <c>web/src/games/portau/game/types.ts</c>. Both hands and the board are
/// public; only the deck order stays on the server.
/// </summary>
public sealed record PortauCardDto(
    string Id,
    string? Suit,
    string? Color,
    string? Rank,
    int? Slot,
    bool Joker,
    bool Fresh);

public sealed record PortauSeatDto(
    string Seat,
    int Score,
    IReadOnlyList<PortauCardDto> Hand,
    int TradesLeft,
    bool Connected,
    bool RematchVote,
    string? Username,
    int? Rating,
    bool Bot,
    bool HasPlayable,
    bool HasSwap,
    bool CanMulligan,
    bool CanTrade,
    bool CanEndTurn);

public sealed record PortauRoomStateDto(
    string Phase,
    string Code,
    int TurnNumber,
    int TurnSeconds,
    int DeadlineMs,
    bool Paused,
    string YourSeat,
    string ActiveSeat,
    bool YourTurn,
    PortauSeatDto You,
    PortauSeatDto Opponent,
    IReadOnlyList<PortauCardDto?> Board,
    int DeckCount,
    int ConsecutiveForfeits,
    bool HasTradedThisTurn,
    string? WinnerSeat,
    string? EndReason,
    bool Rated);

public sealed record PortauTurnDto(
    int TurnNumber,
    string Actor,
    string Action,
    PortauCardDto? Card,
    int? Slot,
    int Points,
    int YourScore,
    int OpponentScore,
    string? MatchWinner,
    string? EndReason);
