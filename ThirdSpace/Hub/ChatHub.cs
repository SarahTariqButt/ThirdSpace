using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ThirdSpace.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
    }
}