namespace FixMyCampus.Api.Security;

public static class AuthCookieDefaults
{
    public const string AccessTokenName = "FMC.Access";
    public const string RefreshTokenName = "FMC.Refresh";
    public const string AccessTokenPath = "/";
    public const string RefreshTokenPath = "/api/auth/cookie";
}
