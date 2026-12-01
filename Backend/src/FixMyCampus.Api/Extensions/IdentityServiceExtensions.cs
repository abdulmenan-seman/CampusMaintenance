using Microsoft.Extensions.DependencyInjection;

namespace FixMyCampus.Api.Extensions;

public static class IdentityServiceExtensions
{
    /// <summary>
    /// Placeholder for API-layer Identity configuration (e.g. cookie settings,
    /// external OAuth providers). Core Identity registration lives in Infrastructure.
    /// </summary>
    public static IServiceCollection AddIdentityServices(this IServiceCollection services)
    {
        return services;
    }
}

