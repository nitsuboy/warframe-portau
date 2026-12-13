using System.Text.Json;
using GameKit.Domain;
using GameKit.Server.Rooms;
using Portau.Domain;

namespace Portau.Server;

/// <summary>
/// Adapts the pure <see cref="PortauMatch"/> to GameKit's rules contract. One
/// completed turn is one framework step; trades keep the turn open, so they do
/// not advance the room clock or switch the active seat.
/// </summary>
public sealed class PortauGameEngine : IGameEngine
{
    public PortauGameEngine(PortauMatch? match = null)
    {
        Match = match ?? new PortauMatch();
    }

    public PortauMatch Match { get; }

    public GamePhase Phase => Match.IsOver ? GamePhase.Over : GamePhase.Active;

    public TurnMode Mode => TurnMode.Alternating;

    public Seat? ActiveSeat => Match.ActiveSeat;

    public Seat? Winner => Match.Winner;

    public bool IsOver => Match.IsOver;

    public bool CanAdvance => Match.CanAdvance;

    /// <summary>Only meaningful in simultaneous games; Portau is alternating.</summary>
    public bool HasActed(Seat seat) => false;

    public bool TryAct(Seat seat, JsonElement action, out string? error)
    {
        if (!PortauGameActions.TryDecode(action, out var decoded))
        {
            error = "invalid_pick";
            return false;
        }

        var ok = decoded.Type switch
        {
            "play" => Match.TryPlay(seat, decoded.CardId, decoded.Slot, out _),
            "swap" => Match.TrySwap(seat, decoded.CardId, out _),
            "trade" => Match.TryTrade(seat, decoded.CardId, out _),
            "mulligan" => Match.TryMulligan(seat, out _),
            "endTurn" => Match.TryEndTurn(seat, out _),
            _ => false,
        };

        // Every expected rejection maps to the kit's generic invalid-pick
        // message; the web already hides illegal actions from the player.
        error = ok ? null : "invalid_pick";
        return ok;
    }

    public GameStep Advance()
    {
        var result = Match.CompleteTurn();
        return new GameStep(StepReason.Action, result.Winner, result.MatchOver, result);
    }

    public GameStep AdvanceTimeout()
    {
        var result = Match.ForfeitTurn();
        return new GameStep(StepReason.Timeout, result.Winner, result.MatchOver, result);
    }

    public bool TryBotAction(Seat seat, out JsonElement action)
    {
        var move = PortauBot.Choose(Match, seat);
        if (move is null)
        {
            action = default;
            return false;
        }

        action = PortauGameActions.Encode(move);
        return true;
    }
}
