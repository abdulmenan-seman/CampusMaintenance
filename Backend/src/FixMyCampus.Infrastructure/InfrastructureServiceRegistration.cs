using FixMyCampus.Application.Interfaces.Audit;
using FixMyCampus.Application.Interfaces.Auth;
using FixMyCampus.Application.Interfaces.Buildings;
using FixMyCampus.Application.Interfaces.Campuses;
using FixMyCampus.Application.Interfaces.Categories;
using FixMyCampus.Application.Interfaces.Dashboard;
using FixMyCampus.Application.Interfaces.Files;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Application.Interfaces.Reports;
using FixMyCampus.Application.Interfaces.Skills;
using FixMyCampus.Application.Interfaces.Sla;
using FixMyCampus.Application.Interfaces.Technicians;
using FixMyCampus.Application.Interfaces.Tickets;
using FixMyCampus.Application.Interfaces.UserCampusAccess;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using FixMyCampus.Infrastructure.Services;
using FixMyCampus.Infrastructure.Services.Audit;
using FixMyCampus.Infrastructure.Services.Dashboard;
using FixMyCampus.Infrastructure.Services.Notifications;
using FixMyCampus.Infrastructure.Services.Reports;
using FixMyCampus.Infrastructure.Services.Sla;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FixMyCampus.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration          configuration)
    {
        // ── EF Core / PostgreSQL ───────────────────────────────────────────────
        var rawConnectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        var formattedConnectionString = FormatNpgsqlConnectionString(rawConnectionString);

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                formattedConnectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        // ── ASP.NET Core Identity ──────────────────────────────────────────────
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit           = true;
            options.Password.RequireLowercase       = true;
            options.Password.RequireUppercase       = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength         = 8;

            options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers      = true;

            options.User.RequireUniqueEmail         = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // ── Application Services ──────────────────────────────────────────────
        services.AddScoped<ITokenService,          TokenService>();
        services.AddScoped<IAuthService,           AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<ICampusService,           CampusService>();
        services.AddScoped<IBuildingService,         BuildingService>();
        services.AddScoped<ICategoryService,         CategoryService>();
        services.AddScoped<ISkillService,            SkillService>();
        services.AddScoped<ITechnicianService,              TechnicianService>();
        services.AddScoped<ITechnicianRecommendationEngine,  TechnicianRecommendationEngine>();
        services.AddScoped<ITicketService,                  TicketService>();
        services.AddScoped<IUserCampusAccessService, UserCampusAccessService>();
        services.AddScoped<IFileStorageService,      LocalFileStorageService>();

        // ── Phase 6 Services (Notifications, Outbox, SLA, Dashboards & Reports) ─
        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));

        var emailProvider = configuration["EmailSettings:Provider"] ?? "Development";
        if (emailProvider.Equals("Brevo", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>();
        }
        else if (emailProvider.Equals("Resend", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IEmailSender, ResendEmailSender>();
        }
        else if (emailProvider.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IEmailSender, MailKitEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, DevLoggingEmailSender>();
        }

        services.AddScoped<IOutboxService,         OutboxService>();
        services.AddScoped<INotificationService,   NotificationService>();
        services.AddScoped<ISlaService,            SlaService>();
        services.AddScoped<IDashboardService,      DashboardService>();
        services.AddScoped<IReportingService,      ReportingService>();
        services.AddScoped<IAuditService,          AuditService>();

        // ── Phase 6 Hosted Background Workers ─────────────────────────────────
        services.AddHostedService<OutboxProcessorWorker>();
        services.AddHostedService<SlaMonitorWorker>();

        return services;
    }

    private static string FormatNpgsqlConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return connectionString;

        if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(connectionString);
            var userInfo = uri.UserInfo.Split(':');
            var username = Uri.UnescapeDataString(userInfo[0]);
            var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
            var port = uri.Port > 0 ? uri.Port : 5432;
            var database = uri.AbsolutePath.TrimStart('/');
            return $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true";
        }

        return connectionString;
    }
}

