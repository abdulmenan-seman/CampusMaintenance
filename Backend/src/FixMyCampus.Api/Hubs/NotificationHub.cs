using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FixMyCampus.Api.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}
