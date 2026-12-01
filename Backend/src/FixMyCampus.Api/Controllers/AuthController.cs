using System.Security.Claims;
using FixMyCampus.Application.DTOs.Auth;
using FixMyCampus.Application.Interfaces.Auth;
using FixMyCampus.Api.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IAuthService         authService,
    IHttpContextAccessor httpContextAccessor,
    IConfiguration       configuration,
    IAntiforgery         antiforgery,
    IWebHostEnvironment  environment)
    : ControllerBase
{
    private readonly int _refreshExpiryDays = int.Parse(
        configuration["JwtSettings:RefreshTokenExpiryDays"] ?? "7");

    private string IpAddress =>
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // GET /api/auth/cookie/csrf
    [HttpGet("cookie/csrf")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCookieAntiforgeryToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { requestToken = tokens.RequestToken });
    }

    // POST /api/auth/cookie/login
    [HttpPost("cookie/login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPerIp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CookieLogin(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) &&
            string.IsNullOrWhiteSpace(request.UniversityId))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["credential"] = ["Provide either Email or UniversityId."]
                }));
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["password"] = ["Password is required."]
                }));
        }

        try
        {
            var result = await authService.LoginAsync(request, IpAddress, ct);
            WriteAuthCookies(result);
            Response.Cookies.Delete("FixMyCampus.Antiforgery");
            return Ok(ToSessionResponse(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication Failed");
        }
        catch (ArgumentException ex)
        {
            return Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Bad Request");
        }
    }

    // POST /api/auth/cookie/refresh
    [HttpPost("cookie/refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPerIp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CookieRefresh(CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(AuthCookieDefaults.RefreshTokenName, out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            ClearAuthCookies();
            return Unauthorized();
        }

        try
        {
            var result = await authService.RefreshAsync(refreshToken, IpAddress, ct);
            WriteAuthCookies(result);
            return Ok(ToSessionResponse(result));
        }
        catch (UnauthorizedAccessException ex)
        {
            ClearAuthCookies();
            return Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Token Refresh Failed");
        }
    }

    // POST /api/auth/cookie/logout
    [HttpPost("cookie/logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CookieLogout(CancellationToken ct)
    {
        if (Request.Cookies.TryGetValue(AuthCookieDefaults.RefreshTokenName, out var refreshToken) &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            await authService.RevokeAsync(refreshToken, IpAddress, ct);
        }

        ClearAuthCookies();
        return NoContent();
    }

    // GET /api/auth/cookie/session
    [HttpGet("cookie/session")]
    [Authorize(Policy = "RequireAuthenticated")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult CookieSession()
    {
        var userId = User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty;
        var roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray();
        var mustChange = User.FindFirst("must_change_pwd")?.Value == "true";

        return Ok(new AuthSessionResponse(userId, email, roles, null, mustChange));
    }

    // POST /api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPerIp")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) &&
            string.IsNullOrWhiteSpace(request.UniversityId))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["credential"] = ["Provide either Email or UniversityId."]
                }));
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["password"] = ["Password is required."]
                }));
        }

        try
        {
            var result = await authService.LoginAsync(request, IpAddress, ct);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                title:      "Authentication Failed");
        }
        catch (ArgumentException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Bad Request");
        }
    }

    // POST /api/auth/refresh
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthPerIp")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["Refresh token is required."]
                }));
        }

        try
        {
            var result = await authService.RefreshAsync(request.RefreshToken, IpAddress, ct);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                title:      "Token Refresh Failed");
        }
    }

    // POST /api/auth/revoke
    [HttpPost("revoke")]
    [AllowAnonymous]  // Allow unauthenticated logout (token may already be expired)
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Revoke(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["Refresh token is required."]
                }));
        }

        await authService.RevokeAsync(request.RefreshToken, IpAddress, ct);
        return NoContent();
    }

    // PUT /api/auth/change-password
    [HttpPut("change-password")]
    [Authorize(Policy = "RequireAuthenticated")]
    [ProducesResponseType(typeof(AuthSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct)
    {
        if (request.NewPassword != request.ConfirmNewPassword)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["confirmNewPassword"] = ["Passwords do not match."]
                }));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        if (userId is null)
            return Unauthorized();

        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var response = await authService.ChangePasswordAsync(userId, request, ip, ct);

            if (Request.Cookies.ContainsKey(AuthCookieDefaults.AccessTokenName))
            {
                WriteAuthCookies(response);
            }

            return Ok(ToSessionResponse(response));
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                title:      "Not Found");
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Password Change Failed");
        }
    }

    private void WriteAuthCookies(AuthResponse response)
    {
        Response.Cookies.Append(
            AuthCookieDefaults.AccessTokenName,
            response.AccessToken,
            CreateAuthCookieOptions(
                AuthCookieDefaults.AccessTokenPath,
                response.AccessTokenExpiry));

        Response.Cookies.Append(
            AuthCookieDefaults.RefreshTokenName,
            response.RefreshToken,
            CreateAuthCookieOptions(
                AuthCookieDefaults.RefreshTokenPath,
                DateTimeOffset.UtcNow.AddDays(_refreshExpiryDays)));
    }

    private void ClearAuthCookies()
    {
        Response.Cookies.Delete(
            AuthCookieDefaults.AccessTokenName,
            CreateAuthCookieOptions(AuthCookieDefaults.AccessTokenPath));

        Response.Cookies.Delete(
            AuthCookieDefaults.RefreshTokenName,
            CreateAuthCookieOptions(AuthCookieDefaults.RefreshTokenPath));
    }

    private CookieOptions CreateAuthCookieOptions(
        string path,
        DateTimeOffset? expires = null)
    {
        var localHttpDevelopment = environment.IsDevelopment() && !Request.IsHttps;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = !localHttpDevelopment,
            SameSite = localHttpDevelopment ? SameSiteMode.Lax : SameSiteMode.None,
            Path = path,
            Expires = expires,
            IsEssential = true
        };
    }

    private static AuthSessionResponse ToSessionResponse(AuthResponse response) =>
        new(response.UserId, response.Email, response.Roles, response.AccessTokenExpiry, response.MustChangePassword);
}
