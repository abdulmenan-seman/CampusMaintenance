using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FixMyCampus.Api.Extensions;
using FixMyCampus.Api.Hubs;
using FixMyCampus.Api.Middleware;
using FixMyCampus.Api.Security;
using FixMyCampus.Api.Services;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Infrastructure;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ── Services ───────────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "FixMyCampus.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = builder.Environment.IsDevelopment()
        ? SameSiteMode.Lax
        : SameSiteMode.None;
    options.Cookie.Path = "/";
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            if (string.IsNullOrWhiteSpace(origin)) return false;
            try
            {
                var uri = new Uri(origin);
                return uri.Host == "localhost"
                    || uri.Host == "127.0.0.1"
                    || uri.Host.EndsWith(".netlify.app", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.EndsWith(".onrender.com", StringComparison.OrdinalIgnoreCase)
                    || allowedOrigins.Contains(origin);
            }
            catch
            {
                return false;
            }
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

// Global Exception Handling & ProblemDetails
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// SignalR Real-Time Notification Pipeline (§15.1, §6.3)
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();
builder.Services.AddScoped<IRealTimeNotificationPublisher, RealTimeNotificationPublisher>();

// OpenAPI & API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

// Infrastructure (DbContext, Identity, Application Services)
builder.Services.AddInfrastructureServices(builder.Configuration);

// API-layer concerns
builder.Services.AddIdentityServices();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorizationPolicies();

// Forwarded headers for reverse proxies (nginx/traefik/ALB)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Per-IP Rate Limiting for Auth endpoints
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("AuthPerIp", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window               = TimeSpan.FromMinutes(1),
                PermitLimit          = 10,
                QueueLimit           = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// HttpContext accessor (needed to resolve IP addresses in services)
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// ── Database Migration & Seed ──────────────────────────────────────────────────
await using (var scope = app.Services.CreateAsyncScope())
{
    var db     = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var roles  = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users  = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        // Support clean database reset on startup (§15.6)
        bool resetDb = args.Contains("--reset-db") || config.GetValue<bool>("ResetDatabaseOnStartup");
        if (resetDb)
        {
            logger.LogWarning("RESETTING DATABASE: Dropping database as requested by --reset-db / ResetDatabaseOnStartup...");
            await db.Database.EnsureDeletedAsync();
            logger.LogInformation("Database dropped successfully.");
        }

        // Apply all pending migrations (creates database if it does not exist)
        logger.LogInformation("Applying database migrations...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");

        // Seed full multi-tenant workflow ecosystem
        await DatabaseSeeder.SeedAllAsync(db, roles, users, config, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred during database migration or seeding.");
    }
}

// ── HTTP Pipeline ──────────────────────────────────────────────────────────────
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Swagger UI at /swagger
    app.UseSwagger();
    app.UseSwaggerUI();

    // Scalar API Reference at /scalar/v1
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("FixMyCampus API Reference")
               .WithTheme(ScalarTheme.Moon);
    });
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseRateLimiter();

app.UseAuthentication();   // Must be before UseAuthorization
app.UseMiddleware<CookieAntiforgeryMiddleware>();
app.UseAuthorization();

// Dedicated 403 middleware for users flagged with MustChangePassword
app.UseMiddleware<MustChangePasswordMiddleware>();

// Lightweight health check endpoints for uptime monitors and keep-alive pingers
app.MapGet("/", () => Results.Ok(new { service = "FixMyCampus API", status = "Online" }));
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }));
app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }));

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHub<NotificationHub>("/api/hubs/notifications");

app.Run();
