using Microsoft.AspNetCore.SignalR;

namespace CaroGame.Api.Hubs;

public class GameHub : Hub
{
    public Task JoinGame(Guid gameId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, gameId.ToString());
}