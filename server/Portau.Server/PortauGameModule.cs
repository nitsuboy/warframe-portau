using GameKit.Domain;
using GameKit.Server.Rooms;
using Portau.Domain;

namespace Portau.Server;

/// <summary>
/// Describes Portau to the generic server: engine creation, bot timing and the
/// per-seat projections. Hands are public by design; the deck order never
/// leaves this process.
/// </summary>
public sealed class PortauGameModule : IGameModule
{
    public string GameId => "portau";

    public string WinReason => "score";

    public IGameEngine NewEngine() => new PortauGameEngine();

    public int BotDelayMs(int turnSeconds) =>
        Math.Clamp(turnSeconds * 1000 / 6, 350, 2000);

    public object StateView(Room room, Seat viewer)
    {
        var match = MatchOf(room);
        var you = room.SeatOf(viewer);
        var opponent = room.SeatOf(viewer.Opponent());
        var board = match.Board
            .Select(card => card is null ? null : CardView(card, false))
            .ToArray();

        return new PortauRoomStateDto(
            Phase: PhaseName(room.Phase),
            Code: room.Code,
            TurnNumber: room.RoundNumber,
            TurnSeconds: room.TurnSeconds,
            DeadlineMs: room.DeadlineInMs(),
            Paused: room.Paused,
            YourSeat: SeatName(viewer),
            ActiveSeat: SeatName(match.ActiveSeat),
            YourTurn: !match.IsOver && match.ActiveSeat == viewer,
            You: SeatView(viewer, match, you),
            Opponent: SeatView(viewer.Opponent(), match, opponent),
            Board: board,
            DeckCount: match.DeckCount,
            ConsecutiveForfeits: match.ConsecutiveForfeits,
            HasTradedThisTurn: match.HasTradedThisTurn,
            WinnerSeat: match.Winner is { } winner ? SeatName(winner) : null,
            EndReason: room.EndReason,
            Rated: room.Ranked);
    }

    public object StepView(GameStep step, Seat viewer) =>
        step.Payload is PortauTurnResult result
            ? TurnView(result, viewer)
            : throw new InvalidOperationException("Portau steps must carry a PortauTurnResult payload.");

    private static PortauSeatDto SeatView(Seat seat, PortauMatch match, RoomSeat? roomSeat) =>
        new(
            Seat: SeatName(seat),
            Score: match.ScoreOf(seat),
            Hand: match.HandOf(seat)
                .Select(card => CardView(card, match.IsFresh(seat, card.Id)))
                .ToArray(),
            TradesLeft: match.TradesLeft(seat),
            Connected: roomSeat?.Connected ?? false,
            RematchVote: roomSeat?.RematchVote ?? false,
            Username: roomSeat?.Username,
            Rating: roomSeat?.Rating,
            Bot: roomSeat?.IsBot ?? false,
            HasPlayable: match.HasPlayable(seat),
            HasSwap: match.HasSwap(seat),
            CanMulligan: match.CanMulligan(seat),
            CanTrade: match.CanTrade(seat),
            CanEndTurn: match.CanEndTurn(seat));

    private static PortauTurnDto TurnView(PortauTurnResult result, Seat viewer)
    {
        var matchWinner = result.MatchOver
            ? result.Winner is null
                ? "draw"
                : result.Winner == viewer ? "you" : "opponent"
            : null;

        var endReason = result.MatchOver
            ? result.Action == PortauTurnAction.Timeout ? "forfeit" : "score"
            : null;

        return new PortauTurnDto(
            TurnNumber: result.TurnNumber,
            Actor: result.Actor == viewer ? "you" : "opponent",
            Action: ActionName(result.Action),
            Card: result.Card is null ? null : CardView(result.Card, false),
            Slot: result.Slot,
            Points: result.Points,
            YourScore: result.ScoreFor(viewer),
            OpponentScore: result.ScoreFor(viewer.Opponent()),
            MatchWinner: matchWinner,
            EndReason: endReason);
    }

    private static PortauCardDto CardView(PortauCard card, bool fresh) =>
        new(
            Id: card.Id,
            Suit: card.Suit?.ToString().ToLowerInvariant(),
            Color: card.Color?.ToString().ToLowerInvariant(),
            Rank: card.IsJoker ? null : card.RankName,
            Slot: card.IsJoker ? null : card.Slot,
            Joker: card.IsJoker,
            Fresh: fresh);

    private static PortauMatch MatchOf(Room room) =>
        room.Engine is PortauGameEngine engine
            ? engine.Match
            : throw new InvalidOperationException("Room engine is not a PortauGameEngine.");

    private static string ActionName(PortauTurnAction action) => action switch
    {
        PortauTurnAction.Play => "play",
        PortauTurnAction.Swap => "swap",
        PortauTurnAction.Mulligan => "mulligan",
        PortauTurnAction.EndTurn => "endTurn",
        PortauTurnAction.Timeout => "timeout",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    private static string SeatName(Seat seat) => seat == Seat.A ? "A" : "B";

    private static string PhaseName(GamePhase phase) => phase switch
    {
        GamePhase.Waiting => "waiting",
        GamePhase.Active => "playing",
        _ => "over",
    };
}
