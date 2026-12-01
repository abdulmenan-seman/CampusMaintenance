using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class TicketAssignmentTests
{
    private static (Campus campus, Building building, Category category, ApplicationUser techUser, TechnicianProfile profile, TechnicianCampus grant)
        SeedMasterData(ApplicationDbContext context)
    {
        var campus = new Campus("Central Campus", "CC", "UTC");
        var building = new Building(campus.Id, "Science Wing", "SCI");
        var category = new Category("Plumbing", "Plumbing", TicketPriority.Medium);

        var techUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Alex",
            LastName = "Tech",
            Email = "alex@fixmycampus.dev",
            UniversityId = "T-100"
        };
        var profile = new TechnicianProfile(Guid.Parse(techUser.Id), "EMP-100");
        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        context.Campuses.Add(campus);
        context.Buildings.Add(building);
        context.Categories.Add(category);
        context.Users.Add(techUser);
        context.TechnicianProfiles.Add(profile);
        context.TechnicianCampuses.Add(grant);
        context.SaveChanges();

        return (campus, building, category, techUser, profile, grant);
    }

    [Fact]
    public async Task AssignTechnicianAsync_ApprovedTicket_SucceedsAndTransitionsToAssigned()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, techUser, profile, _) = SeedMasterData(context);

        var ticket = new Ticket("TKT-001", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "1", category.Id, TicketPriority.Medium);
        ticket.Approve();
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var adminId = Guid.NewGuid().ToString();
        var service = new TicketService(context, new FakeFileStorageService());
        var request = new AssignTechnicianRequest(profile.Id, "Primary plumber assigned");

        // Act
        var result = await service.AssignTechnicianAsync(ticket.Id, request, adminId, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(profile.Id, result.TechnicianProfileId);
        Assert.Equal("Alex Tech", result.TechnicianName);
        Assert.Equal(AssignmentStatus.Active, result.Status);

        var updatedTicket = await context.Tickets.FindAsync(ticket.Id);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.Assigned, updatedTicket.Status);

        var history = await context.TicketHistories.FirstOrDefaultAsync(h => h.TicketId == ticket.Id && h.EventType == "Assigned");
        Assert.NotNull(history);
    }

    [Fact]
    public async Task AssignTechnicianAsync_SubmittedTicket_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, _, profile, _) = SeedMasterData(context);

        var ticket = new Ticket("TKT-002", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "2", category.Id, TicketPriority.Medium);
        // Not approved! Status is Submitted
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());
        var request = new AssignTechnicianRequest(profile.Id, "Attempt assign");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignTechnicianAsync(ticket.Id, request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task AssignTechnicianAsync_UnauthorizedCampus_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, _, profile, _) = SeedMasterData(context);

        // Revoke campus authorization
        var grant = await context.TechnicianCampuses.FirstAsync(tc => tc.TechnicianProfileId == profile.Id);
        grant.Revoke(DateTimeOffset.UtcNow);

        var ticket = new Ticket("TKT-003", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "3", category.Id, TicketPriority.Medium);
        ticket.Approve();
        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());
        var request = new AssignTechnicianRequest(profile.Id, "Assign revoked tech");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignTechnicianAsync(ticket.Id, request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task ReassignTechnicianAsync_AssignedTicket_EndsPreviousAndTransitionsToNew()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, _, profile1, _) = SeedMasterData(context);

        // Create tech 2
        var techUser2 = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Jordan", LastName = "Tech", Email = "jordan@fixmycampus.dev", UniversityId = "T-200" };
        var profile2 = new TechnicianProfile(Guid.Parse(techUser2.Id), "EMP-200");
        var grant2 = new TechnicianCampus(profile2.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        context.Users.Add(techUser2);
        context.TechnicianProfiles.Add(profile2);
        context.TechnicianCampuses.Add(grant2);

        var ticket = new Ticket("TKT-004", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "4", category.Id, TicketPriority.Medium);
        ticket.Approve();
        ticket.MarkAssigned();
        var assign1 = new TicketAssignment(ticket.Id, profile1.Id, Guid.NewGuid(), DateTimeOffset.UtcNow, "Initial");

        context.Tickets.Add(ticket);
        context.TicketAssignments.Add(assign1);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());
        var request = new ReassignTechnicianRequest(profile2.Id, "Tech 1 was reassigned to emergency");

        // Act
        var result = await service.ReassignTechnicianAsync(ticket.Id, request, Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        Assert.Equal(profile2.Id, result.TechnicianProfileId);
        Assert.Equal("Jordan Tech", result.TechnicianName);

        // Verify previous assignment ended
        var prev = await context.TicketAssignments.FindAsync(assign1.Id);
        Assert.NotNull(prev);
        Assert.Equal(AssignmentStatus.Ended, prev.AssignmentStatus);
        Assert.NotNull(prev.EndedAtUtc);

        // Verify ticket status is Assigned
        var updatedTicket = await context.Tickets.FindAsync(ticket.Id);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.Assigned, updatedTicket.Status);
    }

    [Fact]
    public async Task ReassignTechnicianAsync_InProgressTicket_ReturnsToAssigned()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, _, profile1, _) = SeedMasterData(context);

        var techUser2 = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Taylor", LastName = "Tech", Email = "taylor@fixmycampus.dev", UniversityId = "T-300" };
        var profile2 = new TechnicianProfile(Guid.Parse(techUser2.Id), "EMP-300");
        var grant2 = new TechnicianCampus(profile2.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        context.Users.Add(techUser2);
        context.TechnicianProfiles.Add(profile2);
        context.TechnicianCampuses.Add(grant2);

        var ticket = new Ticket("TKT-005", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "5", category.Id, TicketPriority.Medium);
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress(); // InProgress!

        var assign1 = new TicketAssignment(ticket.Id, profile1.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        assign1.Accept();

        context.Tickets.Add(ticket);
        context.TicketAssignments.Add(assign1);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());
        var request = new ReassignTechnicianRequest(profile2.Id, "Original tech could not complete");

        // Act
        var result = await service.ReassignTechnicianAsync(ticket.Id, request, Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert: ticket status returns to Assigned per Spec §4.14
        var updatedTicket = await context.Tickets.FindAsync(ticket.Id);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.Assigned, updatedTicket.Status);

        var prev = await context.TicketAssignments.FindAsync(assign1.Id);
        Assert.NotNull(prev);
        Assert.Equal(AssignmentStatus.Ended, prev.AssignmentStatus);
    }

    [Fact]
    public async Task ReassignTechnicianAsync_EmptyReason_ThrowsArgumentException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, _, profile1, _) = SeedMasterData(context);

        var ticket = new Ticket("TKT-006", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "6", category.Id, TicketPriority.Medium);
        ticket.Approve();
        ticket.MarkAssigned();

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());
        var request = new ReassignTechnicianRequest(profile1.Id, "   ");

        // Act & Assert (Mandatory reason)
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ReassignTechnicianAsync(ticket.Id, request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task GetTicketAssignmentsAsync_ReturnsHistoryOrderedByDate()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, techUser, profile, _) = SeedMasterData(context);

        var ticket = new Ticket("TKT-007", "Leak", "Leak", Guid.NewGuid(), campus.Id, building.Id, "7", category.Id, TicketPriority.Medium);
        ticket.Approve();
        ticket.MarkAssigned();

        var a1 = new TicketAssignment(ticket.Id, profile.Id, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-2), "First");
        a1.End(DateTimeOffset.UtcNow.AddHours(-1));
        var a2 = new TicketAssignment(ticket.Id, profile.Id, Guid.NewGuid(), DateTimeOffset.UtcNow, "Second");

        context.Tickets.Add(ticket);
        context.TicketAssignments.AddRange(a1, a2);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());

        // Act
        var results = await service.GetTicketAssignmentsAsync(ticket.Id, CancellationToken.None);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.Equal("Second", results[0].AssignmentReason); // Most recent first
        Assert.Equal("Alex Tech", results[0].TechnicianName);
        Assert.Equal(AssignmentStatus.Active, results[0].Status);

        Assert.Equal("First", results[1].AssignmentReason);
        Assert.Equal(AssignmentStatus.Ended, results[1].Status);
    }
}
