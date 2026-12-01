using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class TechnicianRecommendationEngineTests
{
    [Fact]
    public async Task GetRecommendations_FiltersOut_UnauthorizedCampus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campusA = new Campus("Campus A", "CA", "UTC");
        var campusB = new Campus("Campus B", "CB", "UTC");
        var buildingA = new Building(campusA.Id, "Hall A", "HA");
        var category = new Category("General", "General issues", TicketPriority.Medium);

        var techUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "John",
            LastName = "Doe",
            Email = "john@fixmycampus.dev",
            UniversityId = "T-01"
        };
        var profile = new TechnicianProfile(Guid.Parse(techUser.Id), "EMP-01");
        // Authorized only for Campus B
        var grantB = new TechnicianCampus(profile.Id, campusB.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var ticketA = new Ticket("TKT-001", "Leak", "Leak in Hall", Guid.NewGuid(), campusA.Id, buildingA.Id, "101", category.Id, TicketPriority.Medium);

        context.Campuses.AddRange(campusA, campusB);
        context.Buildings.Add(buildingA);
        context.Categories.Add(category);
        context.Users.Add(techUser);
        context.TechnicianProfiles.Add(profile);
        context.TechnicianCampuses.Add(grantB);
        context.Tickets.Add(ticketA);
        await context.SaveChangesAsync();

        var engine = new TechnicianRecommendationEngine(context);

        // Act
        var results = await engine.GetRecommendationsForTicketAsync(ticketA.Id, CancellationToken.None);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public async Task GetRecommendations_FiltersOut_MissingRequiredSkills()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Campus A", "CA", "UTC");
        var building = new Building(campus.Id, "Hall A", "HA");
        var category = new Category("Plumbing", "Plumbing issues", TicketPriority.Medium);
        var plumbingSkill = new Skill("Plumbing");
        var electricalSkill = new Skill("Electrical");

        category.AddRequiredSkill(plumbingSkill.Id);

        var techUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Sparky",
            LastName = "Electrician",
            Email = "sparky@fixmycampus.dev",
            UniversityId = "T-02"
        };
        var profile = new TechnicianProfile(Guid.Parse(techUser.Id), "EMP-02");
        profile.AddSkill(electricalSkill.Id); // Has Electrical, but NOT Plumbing

        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        var ticket = new Ticket("TKT-002", "Drip", "Drip in Hall", Guid.NewGuid(), campus.Id, building.Id, "102", category.Id, TicketPriority.Medium);

        context.Campuses.Add(campus);
        context.Buildings.Add(building);
        context.Categories.Add(category);
        context.Skills.AddRange(plumbingSkill, electricalSkill);
        context.Users.Add(techUser);
        context.TechnicianProfiles.Add(profile);
        context.TechnicianCampuses.Add(grant);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var engine = new TechnicianRecommendationEngine(context);

        // Act
        var results = await engine.GetRecommendationsForTicketAsync(ticket.Id, CancellationToken.None);

        // Assert: sparky excluded because missing plumbing skill
        Assert.Empty(results);
    }

    [Fact]
    public async Task GetRecommendations_SortsBy_LowestWorkloadFirst()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Campus A", "CA", "UTC");
        var building = new Building(campus.Id, "Hall A", "HA");
        var category = new Category("General", "General issues", TicketPriority.Medium);

        // Tech 1: Busy (2 active tickets)
        var user1 = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Busy", LastName = "Bob", Email = "bob@fixmycampus.dev", UniversityId = "T-10" };
        var profile1 = new TechnicianProfile(Guid.Parse(user1.Id), "EMP-10");
        var grant1 = new TechnicianCampus(profile1.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        // Tech 2: Free (0 active tickets)
        var user2 = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Free", LastName = "Fred", Email = "fred@fixmycampus.dev", UniversityId = "T-20" };
        var profile2 = new TechnicianProfile(Guid.Parse(user2.Id), "EMP-20");
        var grant2 = new TechnicianCampus(profile2.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        // Two existing tickets assigned to Tech 1
        var t1 = new Ticket("TKT-101", "Issue 1", "Desc 1", Guid.NewGuid(), campus.Id, building.Id, "1", category.Id, TicketPriority.Low);
        t1.Approve();
        t1.MarkAssigned();
        var assign1 = new TicketAssignment(t1.Id, profile1.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var t2 = new Ticket("TKT-102", "Issue 2", "Desc 2", Guid.NewGuid(), campus.Id, building.Id, "2", category.Id, TicketPriority.Low);
        t2.Approve();
        t2.MarkAssigned();
        t2.MarkInProgress();
        var assign2 = new TicketAssignment(t2.Id, profile1.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        assign2.Accept(); // Accepted status (still active workload!)

        var targetTicket = new Ticket("TKT-103", "New Issue", "Desc 3", Guid.NewGuid(), campus.Id, building.Id, "3", category.Id, TicketPriority.Low);
        targetTicket.Approve();

        context.Campuses.Add(campus);
        context.Buildings.Add(building);
        context.Categories.Add(category);
        context.Users.AddRange(user1, user2);
        context.TechnicianProfiles.AddRange(profile1, profile2);
        context.TechnicianCampuses.AddRange(grant1, grant2);
        context.Tickets.AddRange(t1, t2, targetTicket);
        context.TicketAssignments.AddRange(assign1, assign2);
        await context.SaveChangesAsync();

        var engine = new TechnicianRecommendationEngine(context);

        // Act
        var results = await engine.GetRecommendationsForTicketAsync(targetTicket.Id, CancellationToken.None);

        // Assert: Free Fred should rank first with workload 0, Busy Bob second with workload 2
        Assert.Equal(2, results.Count);
        Assert.Equal("Free Fred", results[0].FullName);
        Assert.Equal(0, results[0].ActiveTicketCount);

        Assert.Equal("Busy Bob", results[1].FullName);
        Assert.Equal(2, results[1].ActiveTicketCount);
    }

    [Fact]
    public async Task GetRecommendations_ZeroSkillsCategory_TreatsAllAuthorizedAsEligible()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Campus A", "CA", "UTC");
        var building = new Building(campus.Id, "Hall A", "HA");
        var category = new Category("Trash Removal", "No specific skill needed", TicketPriority.Low);

        var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "General", LastName = "Worker", Email = "gen@fixmycampus.dev", UniversityId = "T-30" };
        var profile = new TechnicianProfile(Guid.Parse(user.Id), "EMP-30");
        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var ticket = new Ticket("TKT-200", "Trash", "Bin full", Guid.NewGuid(), campus.Id, building.Id, "Lobby", category.Id, TicketPriority.Low);
        ticket.Approve();

        context.Campuses.Add(campus);
        context.Buildings.Add(building);
        context.Categories.Add(category);
        context.Users.Add(user);
        context.TechnicianProfiles.Add(profile);
        context.TechnicianCampuses.Add(grant);
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var engine = new TechnicianRecommendationEngine(context);

        // Act
        var results = await engine.GetRecommendationsForTicketAsync(ticket.Id, CancellationToken.None);

        // Assert: returned even though category has zero required skills
        Assert.Single(results);
        Assert.Equal("General Worker", results[0].FullName);
        Assert.Equal(0, results[0].RequiredSkillCount);
    }

    [Fact]
    public async Task GetRecommendations_NonExistentTicket_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var engine = new TechnicianRecommendationEngine(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            engine.GetRecommendationsForTicketAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
