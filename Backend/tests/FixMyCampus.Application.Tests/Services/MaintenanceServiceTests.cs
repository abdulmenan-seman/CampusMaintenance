using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class MaintenanceServiceTests
{
    private static (Campus campus, Building building, Category category, ApplicationUser techUser, TechnicianProfile profile, Ticket ticket, TicketAssignment assignment)
        SeedMaintenanceContext(ApplicationDbContext context)
    {
        var campus = new Campus("Central Campus", "CC", "UTC");
        var building = new Building(campus.Id, "Science Wing", "SCI");
        var category = new Category("HVAC", "Heating and Cooling", TicketPriority.High);

        var techUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = "Marcus",
            LastName = "Vance",
            Email = "marcus@fixmycampus.dev",
            UniversityId = "T-200"
        };
        var profile = new TechnicianProfile(Guid.Parse(techUser.Id), "EMP-200");
        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        var ticket = new Ticket("TKT-2026-0001", "AC broken", "AC blowing hot air", Guid.NewGuid(), campus.Id, building.Id, "Room 301", category.Id, TicketPriority.High);
        ticket.Approve();
        ticket.MarkAssigned();

        var assignment = new TicketAssignment(ticket.Id, profile.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);

        context.Campuses.Add(campus);
        context.Buildings.Add(building);
        context.Categories.Add(category);
        context.Users.Add(techUser);
        context.TechnicianProfiles.Add(profile);
        context.TechnicianCampuses.Add(grant);
        context.Tickets.Add(ticket);
        context.TicketAssignments.Add(assignment);
        context.SaveChanges();

        return (campus, building, category, techUser, profile, ticket, assignment);
    }

    [Fact]
    public async Task StartWorkAsync_AssignedTicket_TransitionsToInProgressAndAcceptsAssignment()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        var result = await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        Assert.Equal(TicketStatus.InProgress, result.Status);

        var updatedAssignment = await context.TicketAssignments.FirstAsync(ta => ta.TicketId == ticket.Id);
        Assert.Equal(AssignmentStatus.Accepted, updatedAssignment.AssignmentStatus);

        var history = await context.TicketHistories.Where(h => h.TicketId == ticket.Id).ToListAsync();
        Assert.Contains(history, h => h.EventType == "WorkStarted");
    }

    [Fact]
    public async Task StartWorkAsync_CallerNotAssignedTechnician_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, _, _, ticket, _) = SeedMaintenanceContext(context);

        // Another technician
        var otherUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Other", LastName = "Tech", UniversityId = "T-999" };
        var otherProfile = new TechnicianProfile(Guid.Parse(otherUser.Id), "EMP-OTHER");
        context.Users.Add(otherUser);
        context.TechnicianProfiles.Add(otherProfile);
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.StartWorkAsync(ticket.Id, otherUser.Id, CancellationToken.None));
    }

    [Fact]
    public async Task StartWorkAsync_InactiveTechnician_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, profile, ticket, _) = SeedMaintenanceContext(context);

        profile.Deactivate();
        await context.SaveChangesAsync();

        var service = new TicketService(context, new FakeFileStorageService());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None));

        Assert.Equal("Technician profile is inactive.", ex.Message);
    }

    [Fact]
    public async Task PlaceOnHoldAsync_InProgressTicket_TransitionsToOnHoldWithReason()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        var request = new HoldTicketRequest("Waiting on replacement compressor valve from supplier.");
        var result = await service.PlaceOnHoldAsync(ticket.Id, request, techUser.Id, CancellationToken.None);

        Assert.Equal(TicketStatus.OnHold, result.Status);

        var history = await context.TicketHistories.Where(h => h.TicketId == ticket.Id).ToListAsync();
        Assert.Contains(history, h => h.EventType == "WorkHeld" && h.Description!.Contains("compressor valve"));
    }

    [Fact]
    public async Task PlaceOnHoldAsync_EmptyReason_ThrowsArgumentException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        var request = new HoldTicketRequest("   ");
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.PlaceOnHoldAsync(ticket.Id, request, techUser.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ResumeWorkAsync_OnHoldTicket_TransitionsToInProgress()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        await service.PlaceOnHoldAsync(ticket.Id, new HoldTicketRequest("Waiting for parts"), techUser.Id, CancellationToken.None);

        var result = await service.ResumeWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        Assert.Equal(TicketStatus.InProgress, result.Status);

        var history = await context.TicketHistories.Where(h => h.TicketId == ticket.Id).ToListAsync();
        Assert.Contains(history, h => h.EventType == "WorkResumed");
    }

    [Fact]
    public async Task AddWorkLogAsync_InProgressTicket_RecordsLaborAndReturnsDto()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        var request = new CreateWorkLogRequest("Replaced cooling coil and tested coolant pressure.", 90);
        var logDto = await service.AddWorkLogAsync(ticket.Id, request, techUser.Id, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, logDto.Id);
        Assert.Equal("Marcus Vance", logDto.TechnicianName);
        Assert.Equal(90, logDto.TimeSpentMinutes);
        Assert.Contains("cooling coil", logDto.Description);

        var dbLog = await context.WorkLogs.FirstOrDefaultAsync(w => w.TicketId == ticket.Id);
        Assert.NotNull(dbLog);
        Assert.Equal(90, dbLog.TimeSpentMinutes);
    }

    [Fact]
    public async Task GetWorkLogsAsync_ReturnsOrderedLogsWithTechnicianNames()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        await service.AddWorkLogAsync(ticket.Id, new CreateWorkLogRequest("Diagnosis", 30), techUser.Id, CancellationToken.None);
        await service.AddWorkLogAsync(ticket.Id, new CreateWorkLogRequest("Parts installation", 60), techUser.Id, CancellationToken.None);

        var logs = await service.GetWorkLogsAsync(ticket.Id, CancellationToken.None);

        Assert.Equal(2, logs.Count);
        Assert.Equal("Diagnosis", logs[0].Description);
        Assert.Equal("Parts installation", logs[1].Description);
        Assert.All(logs, l => Assert.Equal("Marcus Vance", l.TechnicianName));
    }

    [Fact]
    public async Task SubmitCompletionAsync_InProgressTicket_CreatesPendingCompletionAndTransitionsAssignmentToCompletionSubmitted()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        var request = new SubmitCompletionRequest("Repaired AC coil, vacuumed lines, and verified airflow at 18C.");
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, request, techUser.Id, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, completionDto.Id);
        Assert.Equal(CompletionVerificationStatus.Pending, completionDto.VerificationStatus);
        Assert.Equal("Marcus Vance", completionDto.TechnicianName);

        // Invariant INV-5.3: Ticket remains InProgress!
        var ticketDb = await context.Tickets.FindAsync(ticket.Id);
        Assert.Equal(TicketStatus.InProgress, ticketDb!.Status);

        // Assignment status is CompletionSubmitted
        var assignmentDb = await context.TicketAssignments.FirstAsync(ta => ta.TicketId == ticket.Id);
        Assert.Equal(AssignmentStatus.CompletionSubmitted, assignmentDb.AssignmentStatus);
    }

    [Fact]
    public async Task SubmitCompletionAsync_WithAttachmentEvidence_LinksAttachmentsToCompletion()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        // Pre-upload an attachment
        var attachment = new TicketAttachment(ticket.Id, Guid.Parse(techUser.Id), "keys/evidence1.jpg", "photo.jpg", "image/jpeg", 4096, DateTimeOffset.UtcNow);
        context.TicketAttachments.Add(attachment);
        await context.SaveChangesAsync();

        var request = new SubmitCompletionRequest("Repaired coil", [attachment.Id]);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, request, techUser.Id, CancellationToken.None);

        Assert.Contains(attachment.Id, completionDto.EvidenceAttachmentIds);

        var dbAtt = await context.TicketAttachments.FindAsync(attachment.Id);
        Assert.Equal(completionDto.Id, dbAtt!.CompletionId);
    }

    [Fact]
    public async Task SubmitCompletionAsync_DuplicatePending_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);

        await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Attempt 1"), techUser.Id, CancellationToken.None);

        // Immediate second attempt should fail with INV-5.9
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Attempt 2"), techUser.Id, CancellationToken.None));

        Assert.Contains("already pending verification", ex.Message);
    }

    [Fact]
    public async Task VerifyCompletionAsync_PendingCompletion_ResolvesTicketAndEnforcesTwoPersonRule()
    {
        using var context = TestDbContextFactory.Create();
        var (campus, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Repairs complete"), techUser.Id, CancellationToken.None);

        var adminUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Sarah", LastName = "Admin", Email = "sarah@fixmycampus.dev", UniversityId = "A-100" };
        context.Users.Add(adminUser);
        context.UserCampusAccesses.Add(new UserCampusAccess(Guid.Parse(adminUser.Id), campus.Id, CampusAccessType.CampusAdmin, Guid.NewGuid(), DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();

        var verifyRequest = new VerifyCompletionRequest("Work inspected and approved in person.");
        var verifiedResult = await service.VerifyCompletionAsync(ticket.Id, completionDto.Id, verifyRequest, adminUser.Id, CancellationToken.None);

        Assert.Equal(CompletionVerificationStatus.Verified, verifiedResult.VerificationStatus);
        Assert.Equal(Guid.Parse(adminUser.Id), verifiedResult.VerifiedByUserId);
        Assert.Equal("Sarah Admin", verifiedResult.VerifiedByName);

        var dbTicket = await context.Tickets.FindAsync(ticket.Id);
        Assert.Equal(TicketStatus.Resolved, dbTicket!.Status);
        Assert.NotNull(dbTicket.ResolvedAtUtc);
    }

    [Fact]
    public async Task VerifyCompletionAsync_SameTechnicianVerifying_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Self verification attempt"), techUser.Id, CancellationToken.None);

        // Invariant INV-5.4: Two-Person Rule!
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.VerifyCompletionAsync(ticket.Id, completionDto.Id, new VerifyCompletionRequest("I did great"), techUser.Id, CancellationToken.None));

        Assert.Equal("Technician cannot verify their own completion submission.", ex.Message);
    }

    [Fact]
    public async Task ReturnForReworkAsync_PendingCompletion_RejectsCompletionAndReturnsAssignmentToAccepted()
    {
        using var context = TestDbContextFactory.Create();
        var (campus, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Work finished"), techUser.Id, CancellationToken.None);

        var adminUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Inspector", LastName = "Admin", UniversityId = "A-101" };
        context.Users.Add(adminUser);
        context.UserCampusAccesses.Add(new UserCampusAccess(Guid.Parse(adminUser.Id), campus.Id, CampusAccessType.CampusAdmin, Guid.NewGuid(), DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();

        var reworkRequest = new ReturnForReworkRequest("Coolant leak still present under compressor unit.");
        var reworkResult = await service.ReturnForReworkAsync(ticket.Id, completionDto.Id, reworkRequest, adminUser.Id, CancellationToken.None);

        Assert.Equal(CompletionVerificationStatus.Rejected, reworkResult.VerificationStatus);
        Assert.Equal("Coolant leak still present under compressor unit.", reworkResult.VerificationNotes);

        // Assignment status returned to Accepted!
        var assignmentDb = await context.TicketAssignments.FirstAsync(ta => ta.TicketId == ticket.Id);
        Assert.Equal(AssignmentStatus.Accepted, assignmentDb.AssignmentStatus);

        // Ticket remains InProgress
        var ticketDb = await context.Tickets.FindAsync(ticket.Id);
        Assert.Equal(TicketStatus.InProgress, ticketDb!.Status);
    }

    [Fact]
    public async Task ReturnForReworkAsync_SameTechnicianReturning_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Work finished"), techUser.Id, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReturnForReworkAsync(ticket.Id, completionDto.Id, new ReturnForReworkRequest("Self reject"), techUser.Id, CancellationToken.None));

        Assert.Equal("Technician cannot return their own completion submission for rework.", ex.Message);
    }

    [Fact]
    public async Task ReopenAsync_WithReason_PreservesResolvedAtUtcAndRecordsCustomReason()
    {
        using var context = TestDbContextFactory.Create();
        var (campus, _, _, techUser, _, ticket, _) = SeedMaintenanceContext(context);
        var service = new TicketService(context, new FakeFileStorageService());

        await service.StartWorkAsync(ticket.Id, techUser.Id, CancellationToken.None);
        var completionDto = await service.SubmitCompletionAsync(ticket.Id, new SubmitCompletionRequest("Complete"), techUser.Id, CancellationToken.None);

        var adminUser = new ApplicationUser { Id = Guid.NewGuid().ToString(), FirstName = "Director", LastName = "Admin", UniversityId = "A-102" };
        context.Users.Add(adminUser);
        context.UserCampusAccesses.Add(new UserCampusAccess(Guid.Parse(adminUser.Id), campus.Id, CampusAccessType.CampusAdmin, Guid.NewGuid(), DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();

        await service.VerifyCompletionAsync(ticket.Id, completionDto.Id, new VerifyCompletionRequest(), adminUser.Id, CancellationToken.None);

        var resolvedTicket = await context.Tickets.FindAsync(ticket.Id);
        var originalResolvedAt = resolvedTicket!.ResolvedAtUtc;
        Assert.NotNull(originalResolvedAt);

        // Act: Reopen ticket with reason
        var reopenRequest = new ReopenTicketRequest("Student reported AC started smoking the next day.");
        await service.ReopenAsync(ticket.Id, reopenRequest, adminUser.Id, CancellationToken.None);

        // Assert
        var reopenedTicket = await context.Tickets.FindAsync(ticket.Id);
        Assert.Equal(TicketStatus.Approved, reopenedTicket!.Status);
        Assert.Equal(originalResolvedAt, reopenedTicket.ResolvedAtUtc); // Invariant INV-5.7!

        var history = await context.TicketHistories.Where(h => h.TicketId == ticket.Id).ToListAsync();
        Assert.Contains(history, h => h.EventType == "Reopened" && h.Description!.Contains("AC started smoking"));
    }

    [Fact]
    public async Task GetMyAssignmentsAsync_ReturnsActiveAssignmentsAndExcludesResolvedTickets()
    {
        using var context = TestDbContextFactory.Create();
        var (campus, building, category, techUser, profile, ticket1, _) = SeedMaintenanceContext(context);
        var techService = new TechnicianService(context);

        // Ticket 2 is resolved
        var ticket2 = new Ticket("TKT-2026-0002", "Fixed leak", "Desc", Guid.NewGuid(), campus.Id, building.Id, "Room 100", category.Id, TicketPriority.Medium);
        ticket2.Approve();
        ticket2.MarkAssigned();
        ticket2.MarkInProgress();
        ticket2.MarkResolved(DateTimeOffset.UtcNow);

        var assignment2 = new TicketAssignment(ticket2.Id, profile.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        assignment2.Accept();
        assignment2.MarkCompletionSubmitted();

        context.Tickets.Add(ticket2);
        context.TicketAssignments.Add(assignment2);
        await context.SaveChangesAsync();

        // Act: query technician dashboard
        var assignments = await techService.GetMyAssignmentsAsync(techUser.Id, CancellationToken.None);

        // Assert: only ticket1 is returned, resolved ticket2 is excluded!
        Assert.Single(assignments);
        Assert.Equal(ticket1.Id, assignments[0].TicketId);
        Assert.Equal("AC broken", assignments[0].Title);
        Assert.Equal("Room 301", assignments[0].Room);
    }

    [Fact]
    public async Task GetMyAssignmentsAsync_InactiveTechnician_ThrowsInvalidOperationException()
    {
        using var context = TestDbContextFactory.Create();
        var (_, _, _, techUser, profile, _, _) = SeedMaintenanceContext(context);
        profile.Deactivate();
        await context.SaveChangesAsync();

        var techService = new TechnicianService(context);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            techService.GetMyAssignmentsAsync(techUser.Id, CancellationToken.None));

        Assert.Equal("Technician profile is inactive.", ex.Message);
    }
}
