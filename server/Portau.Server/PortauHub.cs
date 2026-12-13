using GameKit.Server;
using GameKit.Server.Accounts;
using GameKit.Server.Rooms;
using Microsoft.Extensions.Logging;

namespace Portau.Server;

/// <summary>
/// SignalR surface for Portau. The base hub owns identity, accounts, matchmaking
/// and room lifecycle; the game adds one method per action.
/// </summary>
public sealed class PortauHub : GameHubBase<PortauHub>
{
    public PortauHub(
        RoomService<PortauHub> rooms,
        IdentityStore identity,
        AccountService accounts,
        AuthThrottle throttle,
        ConnectionGuard guard,
        ILogger<PortauHub> log)
        : base(rooms, identity, accounts, throttle, guard, log)
    {
    }

    public Task PlayCard(string cardId, int? slot)
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.Play(cardId, slot));
    }

    public Task SwapJoker(string cardId)
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.Swap(cardId));
    }

    public Task TradeCard(string cardId)
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.Trade(cardId));
    }

    public Task Mulligan()
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.Mulligan());
    }

    public Task EndTurn()
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.EndTurn());
    }
}
