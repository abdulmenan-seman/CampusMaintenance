using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class TicketTests
{
    // ── Shared valid test data ──────────────────────────────────────────────
    private static readonly Guid ValidReporterId = Guid.NewGuid();
    private static readonly Guid ValidCampusId = Guid.NewGuid();
    private static readonly Guid ValidBuildingId = Guid.NewGuid();
    private static readonly Guid ValidCategoryId = Guid.NewGuid();
    private const string ValidTicketNumber = "TKT-00001";
    private const string ValidTitle = "Broken projector in room 204";
    private const string ValidDescription = "The projector does not turn on.";
    private const TicketPriority ValidPriority = TicketPriority.Medium;

    private static Ticket CreateValid() =>
        new(ValidTicketNumber, ValidTitle, ValidDescription,
            ValidReporterId, ValidCampusId, ValidBuildingId,
            "204", ValidCategoryId, ValidPriority);

    // ── 1. Construction ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ValidInputs_CreatesSubmittedTicket()
    {
        var ticket = CreateValid();

        Assert.Equal(ValidTicketNumber, ticket.TicketNumber);
        Assert.Equal(ValidTitle, ticket.Title);
        Assert.Equal(ValidDescription, ticket.Description);
        Assert.Equal(ValidReporterId, ticket.ReporterId);
        Assert.Equal(ValidCampusId, ticket.CampusId);
        Assert.Equal(ValidBuildingId, ticket.BuildingId);
        Assert.Equal("204", ticket.Room);
        Assert.Equal(ValidCategoryId, ticket.CategoryId);
        Assert.Equal(ValidPriority, ticket.Priority);
        Assert.Equal(TicketStatus.Submitted, ticket.Status);
        Assert.Null(ticket.DuplicateOfTicketId);
        Assert.Null(ticket.ResolvedAtUtc);
    }

    [Fact]
    public void Constructor_AssignsNonEmptyId()
    {
        Assert.NotEqual(Guid.Empty, CreateValid().Id);
    }

    [Fact]
    public void Constructor_RoomIsOptional_NullRoomAllowed()
    {
        var ticket = new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
            ValidReporterId, ValidCampusId, ValidBuildingId,
            null, ValidCategoryId, ValidPriority);

        Assert.Null(ticket.Room);
    }

    [Fact]
    public void Constructor_WhitespaceRoom_NormalizesToNull()
    {
        var ticket = new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
            ValidReporterId, ValidCampusId, ValidBuildingId,
            "   ", ValidCategoryId, ValidPriority);

        Assert.Null(ticket.Room);
    }

    [Fact]
    public void Constructor_CreatedAt_IsDefaultBeforePersistence()
    {
        Assert.Equal(default, CreateValid().CreatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_InvalidTitle_Throws(string? title)
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, title!, ValidDescription,
                ValidReporterId, ValidCampusId, ValidBuildingId,
                null, ValidCategoryId, ValidPriority));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_InvalidDescription_Throws(string? description)
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, description!,
                ValidReporterId, ValidCampusId, ValidBuildingId,
                null, ValidCategoryId, ValidPriority));
    }

    [Fact]
    public void Constructor_EmptyReporterId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
                Guid.Empty, ValidCampusId, ValidBuildingId,
                null, ValidCategoryId, ValidPriority));
    }

    [Fact]
    public void Constructor_EmptyCampusId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
                ValidReporterId, Guid.Empty, ValidBuildingId,
                null, ValidCategoryId, ValidPriority));
    }

    [Fact]
    public void Constructor_EmptyBuildingId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
                ValidReporterId, ValidCampusId, Guid.Empty,
                null, ValidCategoryId, ValidPriority));
    }

    [Fact]
    public void Constructor_EmptyCategoryId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
                ValidReporterId, ValidCampusId, ValidBuildingId,
                null, Guid.Empty, ValidPriority));
    }

    [Fact]
    public void Constructor_InvalidPriority_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Ticket(ValidTicketNumber, ValidTitle, ValidDescription,
                ValidReporterId, ValidCampusId, ValidBuildingId,
                null, ValidCategoryId, (TicketPriority)99));
    }

    // ── 2. Status transitions ───────────────────────────────────────────────

    [Fact]
    public void Approve_FromSubmitted_SetsApproved()
    {
        var ticket = CreateValid();
        ticket.Approve();
        Assert.Equal(TicketStatus.Approved, ticket.Status);
    }

    [Fact]
    public void Approve_NotSubmitted_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();
        Assert.Throws<InvalidOperationException>(() => ticket.Approve());
    }

    [Fact]
    public void Reject_FromSubmitted_SetsRejected()
    {
        var ticket = CreateValid();
        ticket.Reject("Not in scope.");
        Assert.Equal(TicketStatus.Rejected, ticket.Status);
    }

    [Fact]
    public void Reject_EmptyReason_Throws()
    {
        var ticket = CreateValid();
        Assert.Throws<ArgumentException>(() => ticket.Reject("   "));
    }

    [Fact]
    public void Reject_NotSubmitted_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();
        Assert.Throws<InvalidOperationException>(() => ticket.Reject("reason"));
    }

    [Fact]
    public void MarkAssigned_FromApproved_SetsAssigned()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
    }

    [Theory]
    [InlineData(TicketStatus.Assigned)]
    [InlineData(TicketStatus.InProgress)]
    [InlineData(TicketStatus.OnHold)]
    public void Reassign_FromValidActiveStatuses_SetsAssigned(TicketStatus initialStatus)
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();

        if (initialStatus == TicketStatus.InProgress)
        {
            ticket.MarkInProgress();
        }
        else if (initialStatus == TicketStatus.OnHold)
        {
            ticket.MarkInProgress();
            ticket.PlaceOnHold("Waiting for parts");
        }

        Assert.Equal(initialStatus, ticket.Status);

        ticket.Reassign();

        Assert.Equal(TicketStatus.Assigned, ticket.Status);
    }

    [Theory]
    [InlineData(TicketStatus.Submitted)]
    [InlineData(TicketStatus.Approved)]
    [InlineData(TicketStatus.Rejected)]
    public void Reassign_FromInvalidStatuses_Throws(TicketStatus invalidStatus)
    {
        var ticket = CreateValid();
        if (invalidStatus == TicketStatus.Approved)
            ticket.Approve();
        else if (invalidStatus == TicketStatus.Rejected)
            ticket.Reject("Out of scope");

        Assert.Throws<InvalidOperationException>(() => ticket.Reassign());
    }

    [Fact]
    public void MarkInProgress_FromAssigned_SetsInProgress()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void PlaceOnHold_FromInProgress_SetsStatusOnHold()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();

        ticket.PlaceOnHold("Waiting for replacement circuit breaker");

        Assert.Equal(TicketStatus.OnHold, ticket.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PlaceOnHold_InvalidReason_Throws(string? badReason)
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();

        Assert.Throws<ArgumentException>(() => ticket.PlaceOnHold(badReason!));
    }

    [Fact]
    public void PlaceOnHold_NotInProgress_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();

        Assert.Throws<InvalidOperationException>(() => ticket.PlaceOnHold("Some reason"));
    }

    [Fact]
    public void ResumeWork_FromOnHold_SetsStatusInProgress()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();
        ticket.PlaceOnHold("Waiting for parts");

        ticket.ResumeWork();

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void ResumeWork_NotOnHold_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();

        Assert.Throws<InvalidOperationException>(() => ticket.ResumeWork());
    }

    [Fact]
    public void MarkResolved_FromInProgress_SetsResolvedWithTimestamp()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();
        var resolvedAt = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        ticket.MarkResolved(resolvedAt);

        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Equal(resolvedAt, ticket.ResolvedAtUtc);
    }

    [Fact]
    public void MarkResolved_NotInProgress_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();

        Assert.Throws<InvalidOperationException>(() => ticket.MarkResolved(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Reopen_FromResolved_SetsStatusApproved_PreservesResolvedAtUtc()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();
        var resolvedAt = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        ticket.MarkResolved(resolvedAt);

        ticket.Reopen();

        Assert.Equal(TicketStatus.Approved, ticket.Status);
        Assert.Equal(resolvedAt, ticket.ResolvedAtUtc);
    }

    [Fact]
    public void Reopen_NotResolved_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();
        ticket.MarkAssigned();
        ticket.MarkInProgress();

        Assert.Throws<InvalidOperationException>(() => ticket.Reopen());
    }

    // ── 3. Duplicate handling ───────────────────────────────────────────────

    [Fact]
    public void MarkAsDuplicate_SetsDuplicateOfTicketId_StatusUnchanged()
    {
        var ticket = CreateValid();
        var canonicalId = Guid.NewGuid();

        ticket.MarkAsDuplicate(canonicalId);

        Assert.Equal(TicketStatus.Submitted, ticket.Status);
        Assert.Equal(canonicalId, ticket.DuplicateOfTicketId);
    }

    [Fact]
    public void MarkAsDuplicate_SelfReference_Throws()
    {
        var ticket = CreateValid();
        Assert.Throws<ArgumentException>(() => ticket.MarkAsDuplicate(ticket.Id));
    }

    [Fact]
    public void MarkAsDuplicate_EmptyGuid_Throws()
    {
        var ticket = CreateValid();
        Assert.Throws<ArgumentException>(() => ticket.MarkAsDuplicate(Guid.Empty));
    }

    // ── 4. UpdateByReporter ─────────────────────────────────────────────────

    [Fact]
    public void UpdateByReporter_ValidInputs_UpdatesFields()
    {
        var ticket = CreateValid();
        var newCampus = Guid.NewGuid();
        var newBuilding = Guid.NewGuid();
        var newCategory = Guid.NewGuid();

        ticket.UpdateByReporter("New title", "New desc", newCampus, newBuilding, "305", newCategory);

        Assert.Equal("New title", ticket.Title);
        Assert.Equal("New desc", ticket.Description);
        Assert.Equal(newCampus, ticket.CampusId);
        Assert.Equal(newBuilding, ticket.BuildingId);
        Assert.Equal("305", ticket.Room);
        Assert.Equal(newCategory, ticket.CategoryId);
    }

    [Fact]
    public void UpdateByReporter_NotSubmitted_Throws()
    {
        var ticket = CreateValid();
        ticket.Approve();

        Assert.Throws<InvalidOperationException>(() =>
            ticket.UpdateByReporter("New", "New", ValidCampusId, ValidBuildingId, null, ValidCategoryId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateByReporter_InvalidTitle_ThrowsAndLeavesEntityUnchanged(string? badTitle)
    {
        var ticket = CreateValid();

        Assert.Throws<ArgumentException>(() =>
            ticket.UpdateByReporter(badTitle!, "New desc", ValidCampusId, ValidBuildingId, null, ValidCategoryId));

        Assert.Equal(ValidTitle, ticket.Title);
    }

    // ── 5. ChangePriority ──────────────────────────────────────────────────

    [Fact]
    public void ChangePriority_ValidPriority_UpdatesPriority()
    {
        var ticket = CreateValid();
        ticket.ChangePriority(TicketPriority.Critical);
        Assert.Equal(TicketPriority.Critical, ticket.Priority);
    }

    [Fact]
    public void ChangePriority_InvalidPriority_Throws()
    {
        var ticket = CreateValid();
        Assert.Throws<ArgumentException>(() => ticket.ChangePriority((TicketPriority)99));
    }
}

