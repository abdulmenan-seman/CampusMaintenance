using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<RefreshToken>              RefreshTokens             => Set<RefreshToken>();

    // ── Domain entities ────────────────────────────────────────────────────────
    public DbSet<Campus>                    Campuses                  => Set<Campus>();
    public DbSet<Building>                  Buildings                 => Set<Building>();
    public DbSet<Skill>                     Skills                    => Set<Skill>();
    public DbSet<Category>                  Categories                => Set<Category>();
    public DbSet<CategorySkill>             CategorySkills            => Set<CategorySkill>();
    public DbSet<UserCampusAccess>          UserCampusAccesses        => Set<UserCampusAccess>();
    public DbSet<TechnicianProfile>         TechnicianProfiles        => Set<TechnicianProfile>();
    public DbSet<TechnicianSkill>           TechnicianSkills          => Set<TechnicianSkill>();
    public DbSet<TechnicianCampus>          TechnicianCampuses        => Set<TechnicianCampus>();
    public DbSet<Ticket>                    Tickets                   => Set<Ticket>();
    public DbSet<TicketHistory>             TicketHistories           => Set<TicketHistory>();
    public DbSet<TicketAssignment>          TicketAssignments         => Set<TicketAssignment>();
    public DbSet<TicketCompletion>          TicketCompletions         => Set<TicketCompletion>();
    public DbSet<TicketDuplicateDecision>   TicketDuplicateDecisions  => Set<TicketDuplicateDecision>();
    public DbSet<TicketComment>             TicketComments            => Set<TicketComment>();
    public DbSet<TicketAttachment>          TicketAttachments         => Set<TicketAttachment>();
    public DbSet<WorkLog>                   WorkLogs                  => Set<WorkLog>();

    // ── Phase 6 Supporting Entities ───────────────────────────────────────────
    public DbSet<OutboxMessage>             OutboxMessages            => Set<OutboxMessage>();
    public DbSet<Notification>              Notifications             => Set<Notification>();
    public DbSet<NotificationDelivery>      NotificationDeliveries    => Set<NotificationDelivery>();
    public DbSet<NotificationPreference>    NotificationPreferences   => Set<NotificationPreference>();
    public DbSet<SlaPolicy>                 SlaPolicies               => Set<SlaPolicy>();
    public DbSet<AuditEvent>                AuditEvents               => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Must call base first so Identity tables are configured
        base.OnModelCreating(builder);

        builder.ApplyConfiguration(new ApplicationUserConfiguration());
        builder.ApplyConfiguration(new RefreshTokenConfiguration());

        // ── Domain configurations ──────────────────────────────────────────────
        builder.ApplyConfiguration(new CampusConfiguration());
        builder.ApplyConfiguration(new BuildingConfiguration());
        builder.ApplyConfiguration(new SkillConfiguration());
        builder.ApplyConfiguration(new CategoryConfiguration());
        builder.ApplyConfiguration(new CategorySkillConfiguration());
        builder.ApplyConfiguration(new UserCampusAccessConfiguration());
        builder.ApplyConfiguration(new TechnicianProfileConfiguration());
        builder.ApplyConfiguration(new TechnicianSkillConfiguration());
        builder.ApplyConfiguration(new TechnicianCampusConfiguration());
        builder.ApplyConfiguration(new TicketConfiguration());
        builder.ApplyConfiguration(new TicketHistoryConfiguration());
        builder.ApplyConfiguration(new TicketAssignmentConfiguration());
        builder.ApplyConfiguration(new TicketCompletionConfiguration());
        builder.ApplyConfiguration(new TicketDuplicateDecisionConfiguration());
        builder.ApplyConfiguration(new TicketCommentConfiguration());
        builder.ApplyConfiguration(new TicketAttachmentConfiguration());
        builder.ApplyConfiguration(new WorkLogConfiguration());

        // ── Phase 6 Configurations ─────────────────────────────────────────────
        builder.ApplyConfiguration(new OutboxMessageConfiguration());
        builder.ApplyConfiguration(new NotificationConfiguration());
        builder.ApplyConfiguration(new NotificationDeliveryConfiguration());
        builder.ApplyConfiguration(new NotificationPreferenceConfiguration());
        builder.ApplyConfiguration(new SlaPolicyConfiguration());
        builder.ApplyConfiguration(new AuditEventConfiguration());
    }

    public override int SaveChanges()
        => SaveChangesAsync().GetAwaiter().GetResult();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    // ── Auto-stamp audit timestamps ────────────────────────────────────────────
    private void StampAuditTimestamps()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Property(nameof(AuditableEntity.CreatedAt)).CurrentValue is DateTimeOffset dt && dt == default)
                    {
                        entry.Property(nameof(AuditableEntity.CreatedAt)).CurrentValue = now;
                    }
                    break;

                case EntityState.Modified:
                    entry.Property(nameof(AuditableEntity.UpdatedAt)).CurrentValue = now;
                    // Prevent EF from accidentally overwriting CreatedAt on update
                    entry.Property(nameof(AuditableEntity.CreatedAt)).IsModified = false;
                    break;
            }
        }
    }
}

