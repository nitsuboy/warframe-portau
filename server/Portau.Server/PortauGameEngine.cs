using System.Text.Json;
using GameKit.Domain;
using GameKit.Server.Rooms;
using Portau.Domain;

namespace Portau.Server;

/// <summary>
/// Adapts the pure <see cref="PortauMatch"/> to GameKit's rules contract. The
/// framework owns rooms, clocks and reconnects; this class only translates
/// actions and steps.
/// </summary>
public sealed class PortauGameEngine : IGameEngine
{
    public PortauMatch Match { get; } = new();

    public GamePhase Phase => Match.IsOver ? GamePhase.Over : GamePhase.Active;

    public TurnMode Mode => TurnMode.Simultaneous;

    public Seat? ActiveSeat => null;

    public Seat? Winner => Match.Winner;

    public bool IsOver => Match.IsOver;

    public bool CanAdvance => Match.CanResolve;

    public bool HasActed(Seat seat) => Match.HasPicked(seat);

    public bool TryAct(Seat seat, JsonElement action, out string? error)
    {
        if (!PortauGameActions.TryDecodePick(action, out var pick))
        {
            error = "invalid_action";
            return false;
        }

        return Match.TryPick(seat, pick, out error);
    }

    public GameStep Advance()
    {
        var result = Match.Resolve();
        return new GameStep(StepReason.Action, result.MatchWinner, result.MatchOver, result);
    }

    public GameStep AdvanceTimeout()
    {
        var result = Match.ResolveTimeout();
        return new GameStep(StepReason.Timeout, result.MatchWinner, result.MatchOver, result);
    }

    public bool TryBotAction(Seat seat, out JsonElement action)
    {
        if (Match.IsOver || Match.HasPicked(seat))
        {
            action = default;
            return false;
        }

        action = PortauGameActions.Pick(PortauBot.Choose());
        return true;
    }
}
