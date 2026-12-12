using GameKit.Domain;
using GameKit.Server.Rooms;
using Portau.Domain;

namespace Portau.Server;

/// <summary>
/// Describes Portau to the generic server: engine creation, bot timing and the
/// per-seat projections. Hidden information (the opponent's pending pick) never
/// leaves the server here.
/// </summary>
public sealed class PortauGameModule : IGameModule
{
    public string GameId => "portau";

    public string WinReason => "score";

    public IGameEngine NewEngine() => new PortauGameEngine();

    public int BotDelayMs(int turnSeconds) =>
        Math.Clamp(turnSeconds * 1000 / 4, 400, 2500);

    public object StateView(Room room, Seat viewer)
    {
        var match = MatchOf(room);
        var you = room.SeatOf(viewer);
        var opponent = room.SeatOf(viewer.Opponent());

        return new PortauRoomStateDto(
            Phase: PhaseName(room.Phase),
            Code: room.Code,
            RoundNumber: room.RoundNumber,
            TurnSeconds: room.TurnSeconds,
            DeadlineMs: room.DeadlineInMs(),
            Paused: room.Paused,
            YourSeat: SeatName(viewer),
            You: SeatView(viewer, match, you),
            Opponent: SeatView(viewer.Opponent(), match, opponent),
            WinnerSeat: match.Winner is { } winner ? SeatName(winner) : null,
            EndReason: room.EndReason,
            Rated: room.Ranked);
    }

    public object StepView(GameStep step, Seat viewer) =>
        step.Payload is PortauRoundResult result
            ? RoundView(result, viewer, step.Reason)
            : throw new InvalidOperationException("Portau steps must carry a PortauRoundResult payload.");

    private static PortauSeatDto SeatView(Seat seat, PortauMatch match, RoomSeat? roomSeat) =>
        new(
            Seat: SeatName(seat),
            Score: match.ScoreFor(seat),
            // `Picked` is safe to share; the number itself never leaves the
            // server before the reveal.
            Picked: match.HasPicked(seat),
            Connected: roomSeat?.Connected ?? false,
            RematchVote: roomSeat?.RematchVote ?? false,
            Username: roomSeat?.Username,
            Rating: roomSeat?.Rating,
            Bot: roomSeat?.IsBot ?? false);

    private static PortauRoundDto RoundView(PortauRoundResult result, Seat viewer, StepReason reason)
    {
        var yourPick = viewer == Seat.A ? result.PickA : result.PickB;
        var opponentPick = viewer == Seat.A ? result.PickB : result.PickA;
        var outcome = result.RoundWinner switch
        {
            null => "draw",
            var winner when winner == viewer => "win",
            _ => "lose",
        };

        return new PortauRoundDto(
            RoundNumber: result.RoundNumber,
            YourPick: yourPick,
            OpponentPick: opponentPick,
            Outcome: outcome,
            YourScore: result.ScoreFor(viewer),
            OpponentScore: result.ScoreFor(viewer.Opponent()),
            Reason: reason == StepReason.Timeout ? "timeout" : "reveal",
            MatchWinner: result.MatchWinner is null
                ? null
                : result.MatchWinner == viewer ? "you" : "opponent");
    }

    private static PortauMatch MatchOf(Room room) =>
        room.Engine is PortauGameEngine engine
            ? engine.Match
            : throw new InvalidOperationException("Room engine is not a PortauGameEngine.");

    private static string SeatName(Seat seat) => seat == Seat.A ? "A" : "B";

    private static string PhaseName(GamePhase phase) => phase switch
    {
        GamePhase.Waiting => "waiting",
        GamePhase.Active => "choosing",
        _ => "over",
    };
}
