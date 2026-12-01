using System.Text;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class TicketServiceTests
{
    private static async Task<(Campus Campus, Building Building, Category Category)> SeedBaseEntitiesAsync(FixMyCampus.Infrastructure.Persistence.ApplicationDbContext context)
    {
        var campus = new Campus("Engineering Campus", "ENG", "UTC");
        context.Campuses.Add(campus);

        var building = new Building(campus.Id, "Lab 1", "L1", null, null, null);
        context.Buildings.Add(building);

        var category = new Category("Hardware", null, TicketPriority.Medium);
        context.Categories.Add(category);

        await context.SaveChangesAsync();
        return (campus, building, category);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesTicketWithNumberAndHistory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var request = new CreateTicketRequest(
            "Broken Projector",
            "Projector lamp failed in room 101",
            campus.Id,
            building.Id,
            "Room 101",
            category.Id);

        // Act
        var result = await service.CreateAsync(request, reporterId.ToString(), CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.StartsWith("TKT-", result.TicketNumber);
        Assert.Equal("Broken Projector", result.Title);
        Assert.Equal(TicketStatus.Submitted, result.Status);
        Assert.Equal(TicketPriority.Medium, result.Priority);
        Assert.Equal(reporterId, result.ReporterId);

        var history = await context.TicketHistories.Where(h => h.TicketId == result.Id).ToListAsync();
        Assert.Single(history);
        Assert.Equal("Created", history[0].EventType);
    }

    [Fact]
    public async Task CreateAsync_InactiveCampus_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);
        campus.Deactivate();
        await context.SaveChangesAsync();

        var request = new CreateTicketRequest("Title", "Description", campus.Id, building.Id, "Room 1", category.Id);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_BuildingFromAnotherCampus_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus1, building1, category) = await SeedBaseEntitiesAsync(context);

        var campus2 = new Campus("Medical Campus", "MED", "UTC");
        context.Campuses.Add(campus2);
        await context.SaveChangesAsync();

        // Building1 belongs to campus1, but request specifies campus2
        var request = new CreateTicketRequest("Title", "Description", campus2.Id, building1.Id, "Room 1", category.Id);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_InactiveCategory_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);
        category.Deactivate();
        await context.SaveChangesAsync();

        var request = new CreateTicketRequest("Title", "Description", campus.Id, building.Id, "Room 1", category.Id);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(request, Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingTicket_ReturnsDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var created = await service.CreateAsync(
            new CreateTicketRequest("Broken Chair", "Chair leg snapped", campus.Id, building.Id, "Lab A", category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        // Act
        var result = await service.GetByIdAsync(created.Id, CancellationToken.None);

        // Assert
        Assert.Equal(created.Id, result.Id);
        Assert.Equal("Broken Chair", result.Title);
        Assert.Equal(reporterId, result.ReporterId);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentTicket_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetMyTicketsAsync_ReturnsOnlyTicketsForReporter()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporter1 = Guid.NewGuid();
        var reporter2 = Guid.NewGuid();

        await service.CreateAsync(new CreateTicketRequest("Ticket 1", "Desc 1", campus.Id, building.Id, null, category.Id), reporter1.ToString(), CancellationToken.None);
        await service.CreateAsync(new CreateTicketRequest("Ticket 2", "Desc 2", campus.Id, building.Id, null, category.Id), reporter1.ToString(), CancellationToken.None);
        await service.CreateAsync(new CreateTicketRequest("Ticket 3", "Desc 3", campus.Id, building.Id, null, category.Id), reporter2.ToString(), CancellationToken.None);

        // Act
        var result = await service.GetMyTicketsAsync(reporter1, 1, 10, null, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, t => Assert.True(t.Title.StartsWith("Ticket 1") || t.Title.StartsWith("Ticket 2")));
    }

    [Fact]
    public async Task UpdateByReporterAsync_SubmittedStatus_UpdatesTicketAndHistory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var created = await service.CreateAsync(
            new CreateTicketRequest("Initial Title", "Initial Desc", campus.Id, building.Id, "Room 1", category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        var updateRequest = new UpdateTicketRequest(
            "Updated Title",
            "Updated Desc",
            campus.Id,
            building.Id,
            "Room 2",
            category.Id);

        // Act
        var result = await service.UpdateByReporterAsync(created.Id, updateRequest, reporterId.ToString(), CancellationToken.None);

        // Assert
        Assert.Equal("Updated Title", result.Title);
        Assert.Equal("Updated Desc", result.Description);
        Assert.Equal("Room 2", result.Room);

        var history = await context.TicketHistories.Where(h => h.TicketId == created.Id).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Contains(history, h => h.EventType == "ReporterUpdated");
    }

    [Fact]
    public async Task UpdateByReporterAsync_NotReporter_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var created = await service.CreateAsync(
            new CreateTicketRequest("Title", "Desc", campus.Id, building.Id, null, category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        var updateRequest = new UpdateTicketRequest("New Title", "New Desc", campus.Id, building.Id, null, category.Id);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.UpdateByReporterAsync(created.Id, updateRequest, otherUserId.ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task AddCommentAsync_And_GetCommentsAsync_VisibilityFiltering()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        // Seed roles & staff user
        var staffRole = new IdentityRole { Id = "tech-role-id", Name = "Technician", NormalizedName = "TECHNICIAN" };
        var staffUserId = Guid.NewGuid().ToString();
        context.Roles.Add(staffRole);
        context.UserRoles.Add(new IdentityUserRole<string> { RoleId = staffRole.Id, UserId = staffUserId });
        await context.SaveChangesAsync();

        var reporterId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("AC Leaking", "Water dripping from vent", campus.Id, building.Id, "Room 303", category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        // Reporter adds a public comment
        var reporterComment = await service.AddCommentAsync(
            ticket.Id,
            new CreateCommentRequest("Please hurry, it's wetting the carpet", CommentVisibility.Public),
            reporterId.ToString(),
            CancellationToken.None);

        Assert.Equal(CommentVisibility.Public, reporterComment.Visibility);

        // Staff adds an internal technician note
        var staffComment = await service.AddCommentAsync(
            ticket.Id,
            new CreateCommentRequest("Dispatched technician Bob with ladder and drip pan", CommentVisibility.Internal),
            staffUserId,
            CancellationToken.None);

        Assert.Equal(CommentVisibility.Internal, staffComment.Visibility);

        // Act 1: Reporter retrieves comments -> only sees Public
        var reporterComments = await service.GetCommentsAsync(ticket.Id, reporterId.ToString(), CancellationToken.None);
        Assert.Single(reporterComments);
        Assert.Equal("Please hurry, it's wetting the carpet", reporterComments[0].Content);

        // Act 2: Staff retrieves comments -> sees both Public and Internal
        var staffComments = await service.GetCommentsAsync(ticket.Id, staffUserId, CancellationToken.None);
        Assert.Equal(2, staffComments.Count);
        Assert.Contains(staffComments, c => c.Visibility == CommentVisibility.Internal);
        Assert.Contains(staffComments, c => c.Visibility == CommentVisibility.Public);
    }

    [Fact]
    public async Task AddAttachmentAsync_And_DownloadAttachmentAsync_WorksEndToEnd()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var storage = new FakeFileStorageService();
        var service = new TicketService(context, storage);
        var (campus, building, category) = await SeedBaseEntitiesAsync(context);

        var reporterId = Guid.NewGuid();
        var ticket = await service.CreateAsync(
            new CreateTicketRequest("Damaged Wall", "Wall crack photo attached", campus.Id, building.Id, "Hallway", category.Id),
            reporterId.ToString(),
            CancellationToken.None);

        var fileBytes = Encoding.UTF8.GetBytes("fake image binary content");
        using var fileStream = new MemoryStream(fileBytes);

        // Act 1: Upload attachment
        var attachment = await service.AddAttachmentAsync(
            ticket.Id,
            fileStream,
            "wall_damage.jpg",
            "image/jpeg",
            fileBytes.Length,
            reporterId.ToString(),
            CancellationToken.None);

        // Assert 1: Attachment metadata
        Assert.NotEqual(Guid.Empty, attachment.Id);
        Assert.Equal(ticket.Id, attachment.TicketId);
        Assert.Equal("wall_damage.jpg", attachment.FileName);
        Assert.Equal("image/jpeg", attachment.ContentType);
        Assert.Equal(fileBytes.Length, attachment.FileSize);

        // Act 2: List attachments
        var attachments = await service.GetAttachmentsAsync(ticket.Id, CancellationToken.None);
        Assert.Single(attachments);
        Assert.Equal(attachment.Id, attachments[0].Id);

        // Act 3: Download attachment
        var (downloadStream, contentType, fileName) = await service.DownloadAttachmentAsync(attachment.Id, CancellationToken.None);
        Assert.Equal("image/jpeg", contentType);
        Assert.Equal("wall_damage.jpg", fileName);

        using var ms = new MemoryStream();
        await downloadStream.CopyToAsync(ms);
        Assert.Equal(fileBytes, ms.ToArray());

        // Assert history
        var history = await context.TicketHistories.Where(h => h.TicketId == ticket.Id).ToListAsync();
        Assert.Contains(history, h => h.EventType == "AttachmentAdded");
    }
}

