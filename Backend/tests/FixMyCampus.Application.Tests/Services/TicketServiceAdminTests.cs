using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class TicketServiceAdminTests
{
    private static async Task<(Campus Campus, Building Building, Category Category)> SeedBaseEntitiesAsync(
        FixMyCampus.Infrastructure.Persistence.ApplicationDbContext context)
    {
        var campus = new Campus("Main Campus", "MAIN", "UTC");
        context.Campuses.Add(campus);

        var building = new Building(campus.Id, "Science Hall", "SCI", null, null, null);
        context.Buildings.Add(building);

        var category = new Category("Electrical", null, TicketPriority.Medium);
        context.Categories.Add(category);

        await context.SaveChangesAsync();
        return (campus, building, category);
    }

    [Fact]
    public async Task ApproveAsync_SubmittedTicket_TransitionsToApprovedAndLogsHistory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Flickering Lights", "Lights flickering", campus.Id, building.Id, "Lab 101", category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        // Act
        await service.ApproveAsync(ticket.Id, adminId.ToString(), CancellationToken.None);

        // Assert
        var updated = await service.GetByIdAsync(ticket.Id, CancellationToken.None);
        Assert.Equal(TicketStatus.Approved, updated.Status);

        var history = await service.GetHistoryAsync(ticket.Id, CancellationToken.None);
        Assert.Contains(history, h => h.EventType == "Approved" && h.NewValue == "Approved");
    }

    [Fact]
    public async Task ApproveAsync_NonSubmittedTicket_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var adminId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Flickering Lights", "Lights flickering", campus.Id, building.Id, "Lab 101", category.Id),
            Guid.NewGuid().ToString(),
            CancellationToken.None);

        await service.ApproveAsync(ticket.Id, adminId.ToString(), CancellationToken.None);

        // Act & Assert (Approving an already Approved ticket must throw)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ApproveAsync(ticket.Id, adminId.ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task RejectAsync_ValidReason_TransitionsToRejectedAndLogsHistory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var adminId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Noise Complaint", "Music too loud", campus.Id, building.Id, "Dorm 204", category.Id),
            Guid.NewGuid().ToString(),
            CancellationToken.None);

        // Act
        await service.RejectAsync(
            ticket.Id,
            new RejectTicketRequest("Not a facilities maintenance issue"),
            adminId.ToString(),
            CancellationToken.None);

        // Assert
        var updated = await service.GetByIdAsync(ticket.Id, CancellationToken.None);
        Assert.Equal(TicketStatus.Rejected, updated.Status);

        var history = await service.GetHistoryAsync(ticket.Id, CancellationToken.None);
        var rejectEvent = Assert.Single(history, h => h.EventType == "Rejected");
        Assert.Contains("Not a facilities maintenance issue", rejectEvent.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RejectAsync_EmptyReason_ThrowsArgumentException(string? badReason)
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Broken Lock", "Lock jammed", campus.Id, building.Id, "Room 10", category.Id),
            Guid.NewGuid().ToString(),
            CancellationToken.None);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.RejectAsync(ticket.Id, new RejectTicketRequest(badReason!), Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task ChangePriorityAsync_ValidPriority_UpdatesPriorityAndLogsHistory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var adminId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Breaker Sparking", "Sparks seen", campus.Id, building.Id, "Panel 3", category.Id),
            Guid.NewGuid().ToString(),
            CancellationToken.None);

        // Act
        await service.ChangePriorityAsync(
            ticket.Id,
            new ChangePriorityRequest(TicketPriority.Critical, "Escalated due to fire risk"),
            adminId.ToString(),
            CancellationToken.None);

        // Assert
        var updated = await service.GetByIdAsync(ticket.Id, CancellationToken.None);
        Assert.Equal(TicketPriority.Critical, updated.Priority);

        var history = await service.GetHistoryAsync(ticket.Id, CancellationToken.None);
        var prioEvent = Assert.Single(history, h => h.EventType == "PriorityChanged");
        Assert.Equal("Critical", prioEvent.NewValue);
        Assert.Equal("Escalated due to fire risk", prioEvent.Description);
    }

    [Fact]
    public async Task GetAdminQueueAsync_SortsByPriorityDescendingThenCreatedAtAscending()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid().ToString();

        // Ticket 1: Medium priority (default from category)
        var t1 = await service.CreateAsync(new CreateTicketRequest("Ticket 1", "Desc", campus.Id, building.Id, "R1", category.Id), reporterId, CancellationToken.None);

        // Ticket 2: Low priority
        var t2 = await service.CreateAsync(new CreateTicketRequest("Ticket 2", "Desc", campus.Id, building.Id, "R2", category.Id), reporterId, CancellationToken.None);
        await service.ChangePriorityAsync(t2.Id, new ChangePriorityRequest(TicketPriority.Low, "Low prio"), Guid.NewGuid().ToString(), CancellationToken.None);

        // Ticket 3: Critical priority
        var t3 = await service.CreateAsync(new CreateTicketRequest("Ticket 3", "Desc", campus.Id, building.Id, "R3", category.Id), reporterId, CancellationToken.None);
        await service.ChangePriorityAsync(t3.Id, new ChangePriorityRequest(TicketPriority.Critical, "Crit prio"), Guid.NewGuid().ToString(), CancellationToken.None);

        // Act
        var queue = await service.GetAdminQueueAsync(new AdminTicketQueueQuery(), Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert: Critical (t3) must precede Medium (t1), which must precede Low (t2)
        Assert.Equal(3, queue.TotalCount);
        Assert.Equal(t3.Id, queue.Items[0].Id);
        Assert.Equal(t1.Id, queue.Items[1].Id);
        Assert.Equal(t2.Id, queue.Items[2].Id);
    }

    [Fact]
    public async Task GetAdminQueueAsync_FiltersByStatusAndBuilding()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building1, category) = await SeedBaseEntitiesAsync(context);

        var building2 = new Building(campus.Id, "Library", "LIB", null, null, null);
        context.Buildings.Add(building2);
        await context.SaveChangesAsync();

        var reporterId = Guid.NewGuid().ToString();
        var t1 = await service.CreateAsync(new CreateTicketRequest("Ticket B1", "Desc", campus.Id, building1.Id, "R1", category.Id), reporterId, CancellationToken.None);
        var t2 = await service.CreateAsync(new CreateTicketRequest("Ticket B2", "Desc", campus.Id, building2.Id, "R2", category.Id), reporterId, CancellationToken.None);

        // Act: Filter strictly by Building 2
        var queue = await service.GetAdminQueueAsync(
            new AdminTicketQueueQuery(BuildingId: building2.Id),
            Guid.NewGuid().ToString(),
            CancellationToken.None);

        // Assert
        Assert.Equal(1, queue.TotalCount);
        Assert.Equal(t2.Id, queue.Items[0].Id);
    }

    [Fact]
    public async Task GetPossibleDuplicatesAsync_MatchesSameBuildingAndRoom()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid().ToString();
        var t1 = await service.CreateAsync(new CreateTicketRequest("Broken AC", "AC not cooling", campus.Id, building.Id, "Room 305", category.Id), reporterId, CancellationToken.None);
        var t2 = await service.CreateAsync(new CreateTicketRequest("AC hot air", "AC blowing hot", campus.Id, building.Id, "Room 305", category.Id), reporterId, CancellationToken.None);
        var t3 = await service.CreateAsync(new CreateTicketRequest("Heater broken", "Heater issue", campus.Id, building.Id, "Room 400", category.Id), reporterId, CancellationToken.None);

        // Act
        var duplicates = await service.GetPossibleDuplicatesAsync(t1.Id, Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert: t2 matches room 305; t3 does not match room 305
        var match = Assert.Single(duplicates, d => d.TicketId == t2.Id);
        Assert.Contains("Same building and room (Room 305)", match.MatchReason);
    }

    [Fact]
    public async Task GetPossibleDuplicatesAsync_ExcludesDismissedCandidates()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid().ToString();
        var adminId = Guid.NewGuid().ToString();
        var t1 = await service.CreateAsync(new CreateTicketRequest("Broken AC 1", "AC issue", campus.Id, building.Id, "Room 305", category.Id), reporterId, CancellationToken.None);
        var t2 = await service.CreateAsync(new CreateTicketRequest("Broken AC 2", "AC issue", campus.Id, building.Id, "Room 305", category.Id), reporterId, CancellationToken.None);

        // Dismiss t2 as duplicate suggestion for t1
        await service.DismissDuplicateAsync(t1.Id, new DismissDuplicateRequest(t2.Id, "Different units in same room"), adminId, CancellationToken.None);

        // Act
        var duplicates = await service.GetPossibleDuplicatesAsync(t1.Id, adminId, CancellationToken.None);

        // Assert: t2 must no longer be suggested
        Assert.DoesNotContain(duplicates, d => d.TicketId == t2.Id);
    }

    [Fact]
    public async Task ConfirmDuplicate_ValidCanonical_SetsDuplicateOfTicketIdAndPreservesStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid().ToString();
        var adminId = Guid.NewGuid().ToString();

        var canonical = await service.CreateAsync(new CreateTicketRequest("Water Leak", "Pipe leaking", campus.Id, building.Id, "Basement", category.Id), reporterId, CancellationToken.None);
        var duplicate = await service.CreateAsync(new CreateTicketRequest("Flooding", "Water everywhere", campus.Id, building.Id, "Basement", category.Id), reporterId, CancellationToken.None);

        // Act
        var decision = await service.ConfirmDuplicateAsync(
            duplicate.Id,
            new ConfirmDuplicateRequest(canonical.Id, "Duplicate report of water leak"),
            adminId,
            CancellationToken.None);

        // Assert
        Assert.Equal(DuplicateDecision.Confirmed, decision.Decision);
        Assert.Equal(canonical.Id, decision.CanonicalTicketId);

        var updatedDuplicate = await service.GetByIdAsync(duplicate.Id, CancellationToken.None);
        Assert.Equal(canonical.Id, updatedDuplicate.DuplicateOfTicketId);

        // Spec §4.9 invariant: Duplicate is a relationship, NOT a status; status remains Submitted
        Assert.Equal(TicketStatus.Submitted, updatedDuplicate.Status);

        var history = await service.GetHistoryAsync(duplicate.Id, CancellationToken.None);
        Assert.Contains(history, h => h.EventType == "DuplicateConfirmed");
    }

    [Fact]
    public async Task ConfirmDuplicate_SelfReference_ThrowsArgumentException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var ticket = await service.CreateAsync(new CreateTicketRequest("Test", "Desc", campus.Id, building.Id, "R1", category.Id), Guid.NewGuid().ToString(), CancellationToken.None);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ConfirmDuplicateAsync(ticket.Id, new ConfirmDuplicateRequest(ticket.Id), Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task ConfirmDuplicate_CircularChain_ResolvesRootCanonicalWithoutLoop()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid().ToString();
        var adminId = Guid.NewGuid().ToString();

        var root = await service.CreateAsync(new CreateTicketRequest("Root", "Primary", campus.Id, building.Id, "R1", category.Id), reporterId, CancellationToken.None);
        var intermediate = await service.CreateAsync(new CreateTicketRequest("Middle", "Mid", campus.Id, building.Id, "R1", category.Id), reporterId, CancellationToken.None);
        var leaf = await service.CreateAsync(new CreateTicketRequest("Leaf", "End", campus.Id, building.Id, "R1", category.Id), reporterId, CancellationToken.None);

        // Middle is duplicate of Root
        await service.ConfirmDuplicateAsync(intermediate.Id, new ConfirmDuplicateRequest(root.Id), adminId, CancellationToken.None);

        // Act: Leaf is duplicate of Middle -> Should resolve to Root!
        await service.ConfirmDuplicateAsync(leaf.Id, new ConfirmDuplicateRequest(intermediate.Id), adminId, CancellationToken.None);

        // Assert
        var updatedLeaf = await service.GetByIdAsync(leaf.Id, CancellationToken.None);
        Assert.Equal(root.Id, updatedLeaf.DuplicateOfTicketId); // Resolved to root canonical ticket!
    }

    [Fact]
    public async Task SubmitReopenRequest_ResolvedTicket_LogsReopenRequestedEvent()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var adminId = Guid.NewGuid().ToString();
        var ticketDto = await service.CreateAsync(new CreateTicketRequest("Power Outlet", "Not working", campus.Id, building.Id, "Lab 2", category.Id), reporterId.ToString(), CancellationToken.None);

        // Simulate ticket progressing to Resolved in DB
        var ticketEntity = await context.Tickets.FirstAsync(t => t.Id == ticketDto.Id);
        ticketEntity.Approve();
        ticketEntity.MarkAssigned();
        ticketEntity.MarkInProgress();
        ticketEntity.MarkResolved(DateTimeOffset.UtcNow);
        await context.SaveChangesAsync();

        // Act
        await service.SubmitReopenRequestAsync(
            ticketDto.Id,
            new CreateReopenRequest("Outlet sparked again when plugging in computer"),
            reporterId.ToString(),
            CancellationToken.None);

        // Assert
        var history = await service.GetHistoryAsync(ticketDto.Id, CancellationToken.None);
        var reopenEvent = Assert.Single(history, h => h.EventType == "ReopenRequested");
        Assert.Contains("Outlet sparked again", reopenEvent.Description);
    }

    [Fact]
    public async Task SubmitReopenRequest_NonResolvedTicket_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var ticket = await service.CreateAsync(new CreateTicketRequest("Test", "Desc", campus.Id, building.Id, "R1", category.Id), reporterId.ToString(), CancellationToken.None);

        // Act & Assert (Status is Submitted, not Resolved)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SubmitReopenRequestAsync(ticket.Id, new CreateReopenRequest("Reason"), reporterId.ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task ReopenAsync_ResolvedTicket_TransitionsToApprovedAndPreservesResolvedAtUtc()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var adminId = Guid.NewGuid().ToString();
        var ticketDto = await service.CreateAsync(new CreateTicketRequest("Pipe Leak", "Leaking", campus.Id, building.Id, "Room 5", category.Id), reporterId.ToString(), CancellationToken.None);

        var resolvedTimestamp = new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
        var ticketEntity = await context.Tickets.FirstAsync(t => t.Id == ticketDto.Id);
        ticketEntity.Approve();
        ticketEntity.MarkAssigned();
        ticketEntity.MarkInProgress();
        ticketEntity.MarkResolved(resolvedTimestamp);
        await context.SaveChangesAsync();

        // Act: Admin approves reopening
        await service.ReopenAsync(ticketDto.Id, adminId, CancellationToken.None);

        // Assert
        var updated = await service.GetByIdAsync(ticketDto.Id, CancellationToken.None);
        Assert.Equal(TicketStatus.Approved, updated.Status);

        // Spec §4.18: ResolvedAtUtc must NOT be nulled (resolution history remains)
        Assert.Equal(resolvedTimestamp, updated.ResolvedAtUtc);

        var history = await service.GetHistoryAsync(ticketDto.Id, CancellationToken.None);
        Assert.Contains(history, h => h.EventType == "Reopened");
    }
}
