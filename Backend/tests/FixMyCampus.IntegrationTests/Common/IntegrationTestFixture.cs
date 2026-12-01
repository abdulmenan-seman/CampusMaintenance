using FixMyCampus.Application.Interfaces.Files;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using FixMyCampus.Infrastructure.Services;
using FixMyCampus.Infrastructure.Services.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.IntegrationTests.Common;

public sealed class IntegrationTestFixture : IDisposable
{
    public ApplicationDbContext Context { get; }
    public FakeFileStorageService FileStorage { get; }
    public OutboxService OutboxService { get; }
    public TicketService TicketService { get; }
    public TechnicianService TechnicianService { get; }
    public TechnicianRecommendationEngine RecommendationEngine { get; }
    public CampusService CampusService { get; }
    public CategoryService CategoryService { get; }
    public SkillService SkillService { get; }
    public UserCampusAccessService CampusAccessService { get; }

    // Seeded Entities & IDs
    public Campus CampusNorth { get; private set; } = null!;
    public Campus CampusSouth { get; private set; } = null!;
    public Building BuildingNorth { get; private set; } = null!;
    public Building BuildingSouth { get; private set; } = null!;
    public Category CategoryPlumbing { get; private set; } = null!;
    public Category CategoryHVAC { get; private set; } = null!;
    public Skill SkillPlumbing { get; private set; } = null!;
    public Skill SkillHVAC { get; private set; } = null!;

    // Test User IDs
    public Guid StudentNorthId { get; } = Guid.NewGuid();
    public Guid StaffNorthId { get; } = Guid.NewGuid();
    public Guid CampusAdminNorthId { get; } = Guid.NewGuid();
    public Guid CampusAdminSouthId { get; } = Guid.NewGuid();
    public Guid CentralAdminId { get; } = Guid.NewGuid();
    public Guid SystemAdminId { get; } = Guid.NewGuid();
    public Guid TechnicianNorthUserId { get; } = Guid.NewGuid();
    public Guid TechnicianSouthUserId { get; } = Guid.NewGuid();
    public Guid IndependentVerifierId { get; } = Guid.NewGuid();

    public TechnicianProfile TechnicianNorthProfile { get; private set; } = null!;
    public TechnicianProfile TechnicianSouthProfile { get; private set; } = null!;

    public IntegrationTestFixture()
    {
        var dbName = $"FixMyCampus_Test_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        Context = new ApplicationDbContext(options);
        FileStorage = new FakeFileStorageService();
        OutboxService = new OutboxService(Context);

        TicketService = new TicketService(Context, FileStorage, null, OutboxService);
        TechnicianService = new TechnicianService(Context, null);
        RecommendationEngine = new TechnicianRecommendationEngine(Context);
        CampusService = new CampusService(Context);
        CategoryService = new CategoryService(Context);
        SkillService = new SkillService(Context);
        CampusAccessService = new UserCampusAccessService(Context);
    }

    public async Task InitializeAsync()
    {
        // 1. Seed Campuses
        CampusNorth = new Campus("North Campus", "NC", "Main Academic Campus", "North Campus Drive");
        CampusSouth = new Campus("South Campus", "SC", "South Research Campus", "South Campus Blvd");
        Context.Campuses.AddRange(CampusNorth, CampusSouth);

        // 2. Seed Buildings
        BuildingNorth = new Building(CampusNorth.Id, "Science Hall", "SH-01");
        BuildingSouth = new Building(CampusSouth.Id, "Engineering Lab", "ENG-01");
        Context.Buildings.AddRange(BuildingNorth, BuildingSouth);

        // 3. Seed Skills & Categories
        SkillPlumbing = new Skill("Plumbing Certification", "Pipe repairs, fixtures, valves, drainage");
        SkillHVAC = new Skill("HVAC Specialist", "Heating, ventilation, air conditioning");
        Context.Skills.AddRange(SkillPlumbing, SkillHVAC);

        CategoryPlumbing = new Category("Plumbing", "All water pipes, restrooms, leaks, valves");
        CategoryPlumbing.AddRequiredSkill(SkillPlumbing.Id);

        CategoryHVAC = new Category("HVAC", "Air conditioning, radiators, cooling");
        CategoryHVAC.AddRequiredSkill(SkillHVAC.Id);
        Context.Categories.AddRange(CategoryPlumbing, CategoryHVAC);

        // 4. Seed User Campus Access Grants
        Context.UserCampusAccesses.AddRange(
            new UserCampusAccess(StudentNorthId, CampusNorth.Id, CampusAccessType.Student, SystemAdminId, DateTimeOffset.UtcNow),
            new UserCampusAccess(StaffNorthId, CampusNorth.Id, CampusAccessType.Staff, SystemAdminId, DateTimeOffset.UtcNow),
            new UserCampusAccess(CampusAdminNorthId, CampusNorth.Id, CampusAccessType.CampusAdmin, SystemAdminId, DateTimeOffset.UtcNow),
            new UserCampusAccess(CampusAdminSouthId, CampusSouth.Id, CampusAccessType.CampusAdmin, SystemAdminId, DateTimeOffset.UtcNow),
            new UserCampusAccess(IndependentVerifierId, CampusNorth.Id, CampusAccessType.CampusAdmin, SystemAdminId, DateTimeOffset.UtcNow)
        );

        // 5. Seed Technician Profiles & Authorizations
        TechnicianNorthProfile = new TechnicianProfile(TechnicianNorthUserId, "EMP-N01", "North Master Plumber");
        TechnicianNorthProfile.AddSkill(SkillPlumbing.Id);

        TechnicianSouthProfile = new TechnicianProfile(TechnicianSouthUserId, "EMP-S01", "South Plumber");
        TechnicianSouthProfile.AddSkill(SkillPlumbing.Id);

        Context.TechnicianProfiles.AddRange(TechnicianNorthProfile, TechnicianSouthProfile);

        Context.TechnicianCampuses.AddRange(
            new TechnicianCampus(TechnicianNorthProfile.Id, CampusNorth.Id, CentralAdminId, DateTimeOffset.UtcNow),
            new TechnicianCampus(TechnicianSouthProfile.Id, CampusSouth.Id, CentralAdminId, DateTimeOffset.UtcNow)
        );

        // 6. Seed Application Users for Identity lookups
        Context.Users.AddRange(
            new ApplicationUser
            {
                Id = StudentNorthId.ToString(),
                UserName = "student@north.campus",
                Email = "student@north.campus",
                FirstName = "Student",
                LastName = "North",
                UniversityId = "STU-001",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = CampusAdminNorthId.ToString(),
                UserName = "admin@north.campus",
                Email = "admin@north.campus",
                FirstName = "Admin",
                LastName = "North",
                UniversityId = "ADM-001",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = CampusAdminSouthId.ToString(),
                UserName = "admin@south.campus",
                Email = "admin@south.campus",
                FirstName = "Admin",
                LastName = "South",
                UniversityId = "ADM-002",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = CentralAdminId.ToString(),
                UserName = "central@fixmycampus.dev",
                Email = "central@fixmycampus.dev",
                FirstName = "Central",
                LastName = "Coordinator",
                UniversityId = "CEN-001",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = SystemAdminId.ToString(),
                UserName = "sysadmin@fixmycampus.dev",
                Email = "sysadmin@fixmycampus.dev",
                FirstName = "System",
                LastName = "Administrator",
                UniversityId = "SYS-001",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = TechnicianNorthUserId.ToString(),
                UserName = "tech@north.campus",
                Email = "tech@north.campus",
                FirstName = "Plumber",
                LastName = "Bob",
                UniversityId = "TEC-001",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = TechnicianSouthUserId.ToString(),
                UserName = "tech@south.campus",
                Email = "tech@south.campus",
                FirstName = "Plumber",
                LastName = "Alice",
                UniversityId = "TEC-002",
                AccountStatus = AccountStatus.Active
            },
            new ApplicationUser
            {
                Id = IndependentVerifierId.ToString(),
                UserName = "verifier@north.campus",
                Email = "verifier@north.campus",
                FirstName = "Inspector",
                LastName = "Dave",
                UniversityId = "VER-001",
                AccountStatus = AccountStatus.Active
            }
        );

        // 7. Seed Identity Roles
        Context.Roles.AddRange(
            new IdentityRole { Id = "role-student", Name = "Student", NormalizedName = "STUDENT" },
            new IdentityRole { Id = "role-staff", Name = "Staff", NormalizedName = "STAFF" },
            new IdentityRole { Id = "role-campus-admin", Name = "CampusAdmin", NormalizedName = "CAMPUSADMIN" },
            new IdentityRole { Id = "role-central-admin", Name = "CentralAdmin", NormalizedName = "CENTRALADMIN" },
            new IdentityRole { Id = "role-system-admin", Name = "SystemAdmin", NormalizedName = "SYSTEMADMIN" },
            new IdentityRole { Id = "role-technician", Name = "Technician", NormalizedName = "TECHNICIAN" }
        );

        // 8. Assign Roles
        Context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = StudentNorthId.ToString(), RoleId = "role-student" },
            new IdentityUserRole<string> { UserId = StaffNorthId.ToString(), RoleId = "role-staff" },
            new IdentityUserRole<string> { UserId = CampusAdminNorthId.ToString(), RoleId = "role-campus-admin" },
            new IdentityUserRole<string> { UserId = CampusAdminSouthId.ToString(), RoleId = "role-campus-admin" },
            new IdentityUserRole<string> { UserId = CentralAdminId.ToString(), RoleId = "role-central-admin" },
            new IdentityUserRole<string> { UserId = SystemAdminId.ToString(), RoleId = "role-system-admin" },
            new IdentityUserRole<string> { UserId = TechnicianNorthUserId.ToString(), RoleId = "role-technician" },
            new IdentityUserRole<string> { UserId = TechnicianSouthUserId.ToString(), RoleId = "role-technician" },
            new IdentityUserRole<string> { UserId = IndependentVerifierId.ToString(), RoleId = "role-campus-admin" }
        );

        await Context.SaveChangesAsync();
    }

    public void Dispose()
    {
        Context.Database.EnsureDeleted();
        Context.Dispose();
    }
}
