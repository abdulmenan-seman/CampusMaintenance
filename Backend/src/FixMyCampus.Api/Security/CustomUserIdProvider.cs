using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace FixMyCampus.Api.Security;

public class CustomUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        return connection.User?.FindFirst("sub")?.Value 
            ?? connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
