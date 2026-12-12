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

    public Task SubmitPick(int pick)
    {
        AllowMessage();
        return SubmitActionAsync(PortauGameActions.Pick(pick));
    }
}
