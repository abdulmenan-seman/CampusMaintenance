using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Api.Security;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace FixMyCampus.Api.Extensions;

public static class JwtServiceExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration          configuration)
    {
        // Preserve standard JWT claim types (e.g. "sub") without mapping to legacy WS-Fed schemas
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
        JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

        var secret   = configuration["JwtSettings:Secret"]
                       ?? throw new InvalidOperationException("JwtSettings:Secret is not configured.");
        var issuer   = configuration["JwtSettings:Issuer"]   ?? "FixMyCampusApi";
        var audience = configuration["JwtSettings:Audience"] ?? "FixMyCampusClient";
        var key      = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer           = true,
                    ValidIssuer              = issuer,
                    ValidateAudience         = true,
                    ValidAudience            = audience,
                    ValidateLifetime         = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey         = key,
                    ClockSkew                = TimeSpan.Zero,   // No grace period
                    NameClaimType            = "sub",
                    RoleClaimType            = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception is SecurityTokenExpiredException)
                        {
                            context.Response.Headers.Append("Token-Expired", "true");
                        }
                        return Task.CompletedTask;
                    },

                    OnMessageReceived = context =>
                    {
                        if (!context.Request.Headers.ContainsKey("Authorization") &&
                            context.Request.Cookies.TryGetValue(
                                AuthCookieDefaults.AccessTokenName,
                                out var accessToken))
                        {
                            context.Token = accessToken;
                        }

                        // Support WebSockets / SignalR query string token passing
                        var path = context.HttpContext.Request.Path;
                        var isHub = path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase)
                                 || path.StartsWithSegments("/api/hubs", StringComparison.OrdinalIgnoreCase);

                        if (string.IsNullOrEmpty(context.Token) && isHub)
                        {
                            var token = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(token))
                            {
                                context.Token = token;
                            }
                        }

                        return Task.CompletedTask;
                    },

                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.FindFirstValue("sub")
                            ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                        if (string.IsNullOrEmpty(userId))
                        {
                            context.Fail("Invalid token claims.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices
                            .GetRequiredService<ApplicationDbContext>();

                        // Explicit check against null to avoid enum default-value bug
                        var user = await db.Users
                            .Where(u => u.Id == userId)
                            .Select(u => new { u.AccountStatus })
                            .FirstOrDefaultAsync();

                        if (user is null || user.AccountStatus != AccountStatus.Active)
                        {
                            context.Fail("Account is inactive or does not exist.");
                        }
                    }
                };
            });

        return services;
    }
}
