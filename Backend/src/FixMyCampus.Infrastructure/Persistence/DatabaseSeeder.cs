using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FixMyCampus.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private const string DefaultDemoPassword = "Password123!";

    public static async Task SeedAllAsync(
        ApplicationDbContext db,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        // 1. Seed Roles
        await SeedRolesAsync(roleManager, logger);

        // 2. Seed System Admin
        var systemAdmin = await SeedSystemAdminAsync(userManager, configuration, logger);

        // 3. Seed Master Campuses
        var (campusNorth, campusSouth) = await SeedCampusesAsync(db, logger);

        // 4. Seed Campus Buildings
        await SeedBuildingsAsync(db, campusNorth, campusSouth, logger);

        // 5. Seed Skills Master Catalog
        var skills = await SeedSkillsAsync(db, logger);

        // 6. Seed Maintenance Categories with Required Skills
        await SeedCategoriesAsync(db, skills, logger);

        // 7. Seed Global SLA Policies
        await SeedSlaPoliciesAsync(db, logger);

        // 8. Seed Demo Workflow Users with Profiles and Campus Grants
        await SeedWorkflowUsersAsync(db, userManager, systemAdmin?.Id, campusNorth, campusSouth, skills, logger);

        await db.SaveChangesAsync();
        logger.LogInformation("DatabaseSeeder: Successfully seeded complete multi-tenant workflow ecosystem.");
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        string[] roles =
        [
            AppRoles.SystemAdmin,
            AppRoles.CentralAdmin,
            AppRoles.CampusAdmin,
            AppRoles.Technician,
            AppRoles.Staff,
            AppRoles.Student
        ];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Seeded role: {Role}", role);
            }
        }
    }

    private static async Task<ApplicationUser?> SeedSystemAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedAdmin:Email"] ?? "admin@fixmycampus.dev";
        var password = configuration["SeedAdmin:Password"] ?? "Admin@12345!";

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = configuration["SeedAdmin:FirstName"] ?? "System",
            LastName = configuration["SeedAdmin:LastName"] ?? "Admin",
            UniversityId = configuration["SeedAdmin:UniversityId"] ?? "SYS-0001",
            AccountStatus = AccountStatus.Active,
            EmailConfirmed = true,
            MustChangePassword = false
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, AppRoles.SystemAdmin);
            logger.LogInformation("Seeded System Admin: {Email}", email);
            return admin;
        }

        logger.LogError("Failed to seed System Admin: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
        return null;
    }

    private static async Task<(Campus North, Campus South)> SeedCampusesAsync(ApplicationDbContext db, ILogger logger)
    {
        var north = await db.Campuses.FirstOrDefaultAsync(c => c.Code == "NC");
        if (north is null)
        {
            north = new Campus("North Campus", "NC", "UTC", "Primary Academic Campus", "100 University Ave, North District");
            db.Campuses.Add(north);
            logger.LogInformation("Seeded campus: North Campus (NC)");
        }

        var south = await db.Campuses.FirstOrDefaultAsync(c => c.Code == "SC");
        if (south is null)
        {
            south = new Campus("South Campus", "SC", "UTC", "Health Science & Engineering Campus", "500 Innovation Blvd, South District");
            db.Campuses.Add(south);
            logger.LogInformation("Seeded campus: South Campus (SC)");
        }

        await db.SaveChangesAsync();
        return (north, south);
    }

    private static async Task SeedBuildingsAsync(ApplicationDbContext db, Campus north, Campus south, ILogger logger)
    {
        if (!await db.Buildings.AnyAsync(b => b.CampusId == north.Id))
        {
            db.Buildings.AddRange(
                new Building(north.Id, "Science Hall", "SH-01", "Main Chemistry & Physics Labs", "North Quad"),
                new Building(north.Id, "Central Library", "LIB-01", "University Library & Study Rooms", "North Center"),
                new Building(north.Id, "Student Union Center", "SUC-01", "Dining, Clubs, and Student Services", "West Plaza")
            );
            logger.LogInformation("Seeded North Campus buildings (Science Hall, Library, Student Union).");
        }

        if (!await db.Buildings.AnyAsync(b => b.CampusId == south.Id))
        {
            db.Buildings.AddRange(
                new Building(south.Id, "Engineering Complex", "ENG-01", "Mechanical and Electrical Engineering Labs", "South Research Sector"),
                new Building(south.Id, "Health & Medical Center", "MED-01", "Clinical facilities and medical auditoriums", "East Medical Wing")
            );
            logger.LogInformation("Seeded South Campus buildings (Engineering Complex, Health Center).");
        }

        await db.SaveChangesAsync();
    }

    private static async Task<Dictionary<string, Skill>> SeedSkillsAsync(ApplicationDbContext db, ILogger logger)
    {
        var skillsToSeed = new (string Name, string Description)[]
        {
            ("Plumbing & Pipefitting", "Repairs for water supply, drain lines, faucets, pumps, and sanitation fixtures."),
            ("Electrical & Power", "Wiring, breaker panels, high-voltage outlets, lighting fixtures, and power supplies."),
            ("HVAC & Climate Systems", "Air conditioning units, chillers, heating boilers, vents, and thermostats."),
            ("Carpentry & Structural", "Doors, locks, windows, drywall, roofing, and office/classroom furniture."),
            ("Network & IT Cabling", "Ethernet drops, Wi-Fi access points, rack wiring, and telecommunications.")
        };

        var result = new Dictionary<string, Skill>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, desc) in skillsToSeed)
        {
            var existing = await db.Skills.FirstOrDefaultAsync(s => s.Name == name);
            if (existing is null)
            {
                existing = new Skill(name, desc);
                db.Skills.Add(existing);
                logger.LogInformation("Seeded skill: {Skill}", name);
            }
            result[name] = existing;
        }

        await db.SaveChangesAsync();
        return result;
    }

    private static async Task SeedCategoriesAsync(ApplicationDbContext db, Dictionary<string, Skill> skills, ILogger logger)
    {
        var categoriesToSeed = new[]
        {
            (Name: "Water & Plumbing Leak", Desc: "Burst pipes, faucet leaks, clogged restrooms, drain overflows.", Priority: TicketPriority.High, Skill: "Plumbing & Pipefitting"),
            (Name: "Power Outage & Electrical Hazard", Desc: "Exposed wiring, tripped breakers, flickering lights, power surges.", Priority: TicketPriority.Critical, Skill: "Electrical & Power"),
            (Name: "AC & Heating Malfunction", Desc: "Classroom too hot/cold, thermostat error, AC refrigerant leak.", Priority: TicketPriority.Medium, Skill: "HVAC & Climate Systems"),
            (Name: "Broken Furniture & Door Hardware", Desc: "Damaged student desks, loose chairs, broken door locks, hinge repair.", Priority: TicketPriority.Low, Skill: "Carpentry & Structural")
        };

        foreach (var item in categoriesToSeed)
        {
            var existing = await db.Categories.Include(c => c.RequiredSkills).FirstOrDefaultAsync(c => c.Name == item.Name);
            if (existing is null)
            {
                existing = new Category(item.Name, item.Desc, item.Priority);
                if (skills.TryGetValue(item.Skill, out var skill))
                {
                    existing.AddRequiredSkill(skill.Id);
                }
                db.Categories.Add(existing);
                logger.LogInformation("Seeded category: {Category} (Default Priority: {Priority})", item.Name, item.Priority);
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedSlaPoliciesAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.SlaPolicies.AnyAsync())
            return;

        db.SlaPolicies.AddRange(
            new SlaPolicy("Critical Emergency SLA", TicketPriority.Critical, responseTargetHours: 2, resolutionTargetHours: 4, warningThresholdPercentage: 80),
            new SlaPolicy("High Priority SLA", TicketPriority.High, responseTargetHours: 4, resolutionTargetHours: 12, warningThresholdPercentage: 80),
            new SlaPolicy("Medium Priority SLA", TicketPriority.Medium, responseTargetHours: 8, resolutionTargetHours: 24, warningThresholdPercentage: 80),
            new SlaPolicy("Low Priority SLA", TicketPriority.Low, responseTargetHours: 24, resolutionTargetHours: 72, warningThresholdPercentage: 80)
        );

        logger.LogInformation("Seeded default institution-wide SLA policies for all priority tiers.");
        await db.SaveChangesAsync();
    }

    private static async Task SeedWorkflowUsersAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        string? adminUserId,
        Campus north,
        Campus south,
        Dictionary<string, Skill> skills,
        ILogger logger)
    {
        var grantorGuid = Guid.TryParse(adminUserId, out var g) ? g : Guid.NewGuid();

        // 1. Central Admin
        await EnsureUserAsync(
            userManager,
            "central.admin@fixmycampus.dev",
            "Central",
            "Admin",
            "CADM-0001",
            AppRoles.CentralAdmin,
            logger);

        // 2. North Campus Admin
        var northAdmin = await EnsureUserAsync(
            userManager,
            "north.admin@fixmycampus.dev",
            "North",
            "Admin",
            "NADM-0001",
            AppRoles.CampusAdmin,
            logger);

        if (northAdmin is not null && Guid.TryParse(northAdmin.Id, out var northAdminGuid))
        {
            var hasAccess = await db.UserCampusAccesses.AnyAsync(a => a.UserId == northAdminGuid && a.CampusId == north.Id && a.IsActive);
            if (!hasAccess)
            {
                db.UserCampusAccesses.Add(new UserCampusAccess(northAdminGuid, north.Id, CampusAccessType.CampusAdmin, grantorGuid, DateTimeOffset.UtcNow));
                logger.LogInformation("Granted North Campus access to north.admin@fixmycampus.dev");
            }
        }

        // 3. South Campus Admin
        var southAdmin = await EnsureUserAsync(
            userManager,
            "south.admin@fixmycampus.dev",
            "South",
            "Admin",
            "SADM-0001",
            AppRoles.CampusAdmin,
            logger);

        if (southAdmin is not null && Guid.TryParse(southAdmin.Id, out var southAdminGuid))
        {
            var hasAccess = await db.UserCampusAccesses.AnyAsync(a => a.UserId == southAdminGuid && a.CampusId == south.Id && a.IsActive);
            if (!hasAccess)
            {
                db.UserCampusAccesses.Add(new UserCampusAccess(southAdminGuid, south.Id, CampusAccessType.CampusAdmin, grantorGuid, DateTimeOffset.UtcNow));
                logger.LogInformation("Granted South Campus access to south.admin@fixmycampus.dev");
            }
        }

        // 4. North Plumber Technician
        var plumber = await EnsureUserAsync(
            userManager,
            "plumber.north@fixmycampus.dev",
            "Mario",
            "Plumber",
            "TECH-N01",
            AppRoles.Technician,
            logger);

        if (plumber is not null && Guid.TryParse(plumber.Id, out var plumberGuid))
        {
            await EnsureTechnicianProfileAsync(db, plumberGuid, "EMP-N01", "Lead Plumber (North Campus)", north.Id, skills["Plumbing & Pipefitting"].Id, grantorGuid, logger);
        }

        // 5. North Electrician Technician
        var electrician = await EnsureUserAsync(
            userManager,
            "electrician.north@fixmycampus.dev",
            "Nikola",
            "Electrician",
            "TECH-N02",
            AppRoles.Technician,
            logger);

        if (electrician is not null && Guid.TryParse(electrician.Id, out var electricianGuid))
        {
            await EnsureTechnicianProfileAsync(db, electricianGuid, "EMP-N02", "Senior Electrician (North Campus)", north.Id, skills["Electrical & Power"].Id, grantorGuid, logger);
        }

        // 6. South HVAC & Multi-trade Technician
        var southTech = await EnsureUserAsync(
            userManager,
            "tech.south@fixmycampus.dev",
            "Sarah",
            "Technician",
            "TECH-S01",
            AppRoles.Technician,
            logger);

        if (southTech is not null && Guid.TryParse(southTech.Id, out var southTechGuid))
        {
            await EnsureTechnicianProfileAsync(db, southTechGuid, "EMP-S01", "HVAC & Multi-trade Specialist (South Campus)", south.Id, skills["HVAC & Climate Systems"].Id, grantorGuid, logger);
        }

        // 7. Student (North Campus)
        var student = await EnsureUserAsync(
            userManager,
            "student.north@fixmycampus.dev",
            "Alex",
            "Student",
            "STU-2024-001",
            AppRoles.Student,
            logger);

        if (student is not null && Guid.TryParse(student.Id, out var studentGuid))
        {
            var hasAccess = await db.UserCampusAccesses.AnyAsync(a => a.UserId == studentGuid && a.CampusId == north.Id && a.IsActive);
            if (!hasAccess)
            {
                db.UserCampusAccesses.Add(new UserCampusAccess(studentGuid, north.Id, CampusAccessType.Student, grantorGuid, DateTimeOffset.UtcNow));
            }
        }

        // 8. Staff (North Campus)
        var staff = await EnsureUserAsync(
            userManager,
            "staff.north@fixmycampus.dev",
            "Professor",
            "Oak",
            "STAFF-N01",
            AppRoles.Staff,
            logger);

        if (staff is not null && Guid.TryParse(staff.Id, out var staffGuid))
        {
            var hasAccess = await db.UserCampusAccesses.AnyAsync(a => a.UserId == staffGuid && a.CampusId == north.Id && a.IsActive);
            if (!hasAccess)
            {
                db.UserCampusAccesses.Add(new UserCampusAccess(staffGuid, north.Id, CampusAccessType.Staff, grantorGuid, DateTimeOffset.UtcNow));
            }
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string universityId,
        string role,
        ILogger logger)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            UniversityId = universityId,
            AccountStatus = AccountStatus.Active,
            EmailConfirmed = true,
            MustChangePassword = false
        };

        var result = await userManager.CreateAsync(user, DefaultDemoPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Seeded workflow user: {Email} (Role: {Role})", email, role);
            return user;
        }

        logger.LogError("Failed to create user {Email}: {Errors}", email, string.Join(", ", result.Errors.Select(e => e.Description)));
        return null;
    }

    private static async Task EnsureTechnicianProfileAsync(
        ApplicationDbContext db,
        Guid userId,
        string employeeId,
        string description,
        Guid campusId,
        Guid skillId,
        Guid authorizedByUserId,
        ILogger logger)
    {
        var profile = await db.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.UserId == userId);
        if (profile is null)
        {
            profile = new TechnicianProfile(userId, employeeId, description);
            profile.AddSkill(skillId);
            db.TechnicianProfiles.Add(profile);
            await db.SaveChangesAsync();

            db.TechnicianCampuses.Add(new TechnicianCampus(profile.Id, campusId, authorizedByUserId, DateTimeOffset.UtcNow));
            logger.LogInformation("Seeded technician profile and campus authorization for Employee {EmployeeId}", employeeId);
        }
    }
}
