using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class TicketSupportingEntityTests
{
    private static readonly Guid ValidTicketId = Guid.NewGuid();
    private static readonly Guid ValidUserId = Guid.NewGuid();
    private static readonly Guid ValidTechnicianProfileId = Guid.NewGuid();
    private static readonly DateTimeOffset ValidTimestamp = new(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);

    // ═══════════════════════════════════════════════════════════════════════
    // TicketHistory
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketHistory_ValidInputs_CreatesRecord()
    {
        var history = new TicketHistory(ValidTicketId, ValidUserId, "StatusChanged",
            "Submitted", "Approved", "Admin approved the ticket.", ValidTimestamp);

        Assert.Equal(ValidTicketId, history.TicketId);
        Assert.Equal(ValidUserId, history.ActorUserId);
        Assert.Equal("StatusChanged", history.EventType);
        Assert.Equal("Submitted", history.OldValue);
        Assert.Equal("Approved", history.NewValue);
        Assert.NotEqual(Guid.Empty, history.Id);
    }

    [Fact]
    public void TicketHistory_EmptyTicketId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketHistory(Guid.Empty, ValidUserId, "Event", null, null, null, ValidTimestamp));
    }

    [Fact]
    public void TicketHistory_EmptyActorUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketHistory(ValidTicketId, Guid.Empty, "Event", null, null, null, ValidTimestamp));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TicketHistory_InvalidEventType_Throws(string? eventType)
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketHistory(ValidTicketId, ValidUserId, eventType!, null, null, null, ValidTimestamp));
    }

    [Fact]
    public void TicketHistory_WhitespaceOldValue_NormalizesToNull()
    {
        var history = new TicketHistory(ValidTicketId, ValidUserId, "Event", "   ", null, null, ValidTimestamp);
        Assert.Null(history.OldValue);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketAssignment
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketAssignment_ValidInputs_CreatesActiveAssignment()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp, "Qualified for electrical work.");

        Assert.Equal(ValidTicketId, assignment.TicketId);
        Assert.Equal(ValidTechnicianProfileId, assignment.TechnicianProfileId);
        Assert.Equal(ValidUserId, assignment.AssignedByUserId);
        Assert.Equal(AssignmentStatus.Active, assignment.AssignmentStatus);
        Assert.Equal("Qualified for electrical work.", assignment.AssignmentReason);
        Assert.Null(assignment.EndedAtUtc);
    }

    [Fact]
    public void TicketAssignment_EmptyTicketId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketAssignment(Guid.Empty, ValidTechnicianProfileId, ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketAssignment_EmptyTechnicianProfileId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketAssignment(ValidTicketId, Guid.Empty, ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketAssignment_Accept_SetsAccepted()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId, ValidUserId, ValidTimestamp);
        assignment.Accept();
        Assert.Equal(AssignmentStatus.Accepted, assignment.AssignmentStatus);
    }

    [Fact]
    public void TicketAssignment_End_SetsEndedWithTimestamp()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId, ValidUserId, ValidTimestamp);
        var endedAt = ValidTimestamp.AddDays(5);

        assignment.End(endedAt);

        Assert.Equal(AssignmentStatus.Ended, assignment.AssignmentStatus);
        Assert.Equal(endedAt, assignment.EndedAtUtc);
    }

    [Fact]
    public void TicketAssignment_MarkCompletionSubmitted_SetsStatus()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId, ValidUserId, ValidTimestamp);
        assignment.Accept();
        assignment.MarkCompletionSubmitted();
        Assert.Equal(AssignmentStatus.CompletionSubmitted, assignment.AssignmentStatus);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketDuplicateDecision
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketDuplicateDecision_Confirmed_RequiresCanonicalTicketId()
    {
        var canonical = Guid.NewGuid();
        var decision = new TicketDuplicateDecision(ValidTicketId, DuplicateDecision.Confirmed,
            ValidUserId, ValidTimestamp, canonical, "Same location and description.");

        Assert.Equal(DuplicateDecision.Confirmed, decision.Decision);
        Assert.Equal(canonical, decision.CanonicalTicketId);
    }

    [Fact]
    public void TicketDuplicateDecision_Dismissed_CanonicalIsNull()
    {
        var decision = new TicketDuplicateDecision(ValidTicketId, DuplicateDecision.Dismissed,
            ValidUserId, ValidTimestamp, reason: "Different buildings.");

        Assert.Equal(DuplicateDecision.Dismissed, decision.Decision);
        Assert.Null(decision.CanonicalTicketId);
    }

    [Fact]
    public void TicketDuplicateDecision_Confirmed_NullCanonicalId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketDuplicateDecision(ValidTicketId, DuplicateDecision.Confirmed,
                ValidUserId, ValidTimestamp, canonicalTicketId: null));
    }

    [Fact]
    public void TicketDuplicateDecision_Confirmed_SelfReference_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketDuplicateDecision(ValidTicketId, DuplicateDecision.Confirmed,
                ValidUserId, ValidTimestamp, canonicalTicketId: ValidTicketId));
    }

    [Fact]
    public void TicketDuplicateDecision_InvalidDecision_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketDuplicateDecision(ValidTicketId, (DuplicateDecision)99,
                ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketDuplicateDecision_EmptyDecidedByUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketDuplicateDecision(ValidTicketId, DuplicateDecision.Dismissed,
                Guid.Empty, ValidTimestamp));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketCompletion
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketCompletion_ValidInputs_CreatesPendingRecord()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId,
            ValidTimestamp, "Replaced fuse.");

        Assert.Equal(ValidTicketId, completion.TicketId);
        Assert.Equal(ValidTechnicianProfileId, completion.TechnicianProfileId);
        Assert.Equal(CompletionVerificationStatus.Pending, completion.VerificationStatus);
        Assert.Equal("Replaced fuse.", completion.CompletionNotes);
        Assert.Null(completion.VerifiedByUserId);
        Assert.Null(completion.VerifiedAtUtc);
    }

    [Fact]
    public void TicketCompletion_Verify_SetsVerifiedStatus()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        var verifiedAt = ValidTimestamp.AddHours(2);

        completion.Verify(ValidUserId, verifiedAt, "Looks good.");

        Assert.Equal(CompletionVerificationStatus.Verified, completion.VerificationStatus);
        Assert.Equal(ValidUserId, completion.VerifiedByUserId);
        Assert.Equal(verifiedAt, completion.VerifiedAtUtc);
        Assert.Equal("Looks good.", completion.VerificationNotes);
    }

    [Fact]
    public void TicketCompletion_Reject_SetsRejectedStatus()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);

        completion.Reject(ValidUserId, ValidTimestamp.AddHours(1), "Issue persists.");

        Assert.Equal(CompletionVerificationStatus.Rejected, completion.VerificationStatus);
        Assert.Equal("Issue persists.", completion.VerificationNotes);
    }

    [Fact]
    public void TicketCompletion_Verify_EmptyVerifiedByUserId_Throws()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        Assert.Throws<ArgumentException>(() => completion.Verify(Guid.Empty, ValidTimestamp));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // WorkLog
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void WorkLog_ValidInputs_CreatesRecord()
    {
        var log = new WorkLog(ValidTicketId, ValidTechnicianProfileId,
            "Inspected wiring.", ValidTimestamp, 45);

        Assert.Equal(ValidTicketId, log.TicketId);
        Assert.Equal("Inspected wiring.", log.Description);
        Assert.Equal(45, log.TimeSpentMinutes);
    }

    [Fact]
    public void WorkLog_NullTimeSpent_Allowed()
    {
        var log = new WorkLog(ValidTicketId, ValidTechnicianProfileId, "Inspection", ValidTimestamp);
        Assert.Null(log.TimeSpentMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void WorkLog_NonPositiveTimeSpent_Throws(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkLog(ValidTicketId, ValidTechnicianProfileId, "Work", ValidTimestamp, minutes));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WorkLog_InvalidDescription_Throws(string? description)
    {
        Assert.Throws<ArgumentException>(() =>
            new WorkLog(ValidTicketId, ValidTechnicianProfileId, description!, ValidTimestamp));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketComment
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketComment_ValidInputs_CreatesRecord()
    {
        var comment = new TicketComment(ValidTicketId, ValidUserId,
            "Please check room 204.", CommentVisibility.Public, ValidTimestamp);

        Assert.Equal(ValidTicketId, comment.TicketId);
        Assert.Equal(ValidUserId, comment.AuthorUserId);
        Assert.Equal("Please check room 204.", comment.Content);
        Assert.Equal(CommentVisibility.Public, comment.Visibility);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TicketComment_InvalidContent_Throws(string? content)
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketComment(ValidTicketId, ValidUserId, content!, CommentVisibility.Public, ValidTimestamp));
    }

    [Fact]
    public void TicketComment_InvalidVisibility_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketComment(ValidTicketId, ValidUserId, "text", (CommentVisibility)99, ValidTimestamp));
    }

    [Fact]
    public void TicketComment_EmptyAuthorUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketComment(ValidTicketId, Guid.Empty, "text", CommentVisibility.Internal, ValidTimestamp));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketAttachment
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketAttachment_ValidInputs_CreatesRecord()
    {
        var attachment = new TicketAttachment(ValidTicketId, ValidUserId,
            "uploads/abc123.jpg", "photo.jpg", "image/jpeg", 204800, ValidTimestamp);

        Assert.Equal(ValidTicketId, attachment.TicketId);
        Assert.Equal(ValidUserId, attachment.UploadedByUserId);
        Assert.Equal("uploads/abc123.jpg", attachment.StorageKey);
        Assert.Equal("photo.jpg", attachment.FileName);
        Assert.Equal("image/jpeg", attachment.ContentType);
        Assert.Equal(204800, attachment.FileSize);
        Assert.Null(attachment.CompletionId);
    }

    [Fact]
    public void TicketAttachment_WithCompletionId_SetsCompletionId()
    {
        var completionId = Guid.NewGuid();
        var attachment = new TicketAttachment(ValidTicketId, ValidUserId,
            "key", "file.jpg", "image/jpeg", 1024, ValidTimestamp, completionId);

        Assert.Equal(completionId, attachment.CompletionId);
    }

    [Fact]
    public void TicketAttachment_AttachToCompletion_ValidId_SetsCompletionId()
    {
        var attachment = new TicketAttachment(ValidTicketId, ValidUserId,
            "key", "file.jpg", "image/jpeg", 1024, ValidTimestamp);
        var completionId = Guid.NewGuid();

        attachment.AttachToCompletion(completionId);

        Assert.Equal(completionId, attachment.CompletionId);
    }

    [Fact]
    public void TicketAttachment_AttachToCompletion_EmptyId_Throws()
    {
        var attachment = new TicketAttachment(ValidTicketId, ValidUserId,
            "key", "file.jpg", "image/jpeg", 1024, ValidTimestamp);

        Assert.Throws<ArgumentException>(() => attachment.AttachToCompletion(Guid.Empty));
    }

    [Fact]
    public void TicketAttachment_EmptyCompletionId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketAttachment(ValidTicketId, ValidUserId,
                "key", "file.jpg", "image/jpeg", 1024, ValidTimestamp, Guid.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TicketAttachment_NonPositiveFileSize_Throws(long size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new TicketAttachment(ValidTicketId, ValidUserId,
                "key", "file.jpg", "image/jpeg", size, ValidTimestamp));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TicketAttachment_InvalidStorageKey_Throws(string? key)
    {
        Assert.Throws<ArgumentException>(() =>
            new TicketAttachment(ValidTicketId, ValidUserId,
                key!, "file.jpg", "image/jpeg", 1024, ValidTimestamp));
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketAssignment — state guards (new)
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketAssignment_Accept_FromActive_Succeeds()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);

        assignment.Accept();

        Assert.Equal(AssignmentStatus.Accepted, assignment.AssignmentStatus);
    }

    [Fact]
    public void TicketAssignment_Accept_FromNonActive_Throws()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.Accept(); // now Accepted

        Assert.Throws<InvalidOperationException>(() => assignment.Accept());
    }

    [Fact]
    public void TicketAssignment_MarkCompletionSubmitted_FromAccepted_Succeeds()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.Accept();

        assignment.MarkCompletionSubmitted();

        Assert.Equal(AssignmentStatus.CompletionSubmitted, assignment.AssignmentStatus);
    }

    [Fact]
    public void TicketAssignment_MarkCompletionSubmitted_FromActive_Throws()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => assignment.MarkCompletionSubmitted());
    }

    [Fact]
    public void TicketAssignment_End_FromActive_Succeeds()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);

        assignment.End(ValidTimestamp);

        Assert.Equal(AssignmentStatus.Ended, assignment.AssignmentStatus);
        Assert.Equal(ValidTimestamp, assignment.EndedAtUtc);
    }

    [Fact]
    public void TicketAssignment_End_FromAccepted_Succeeds()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.Accept();

        assignment.End(ValidTimestamp);

        Assert.Equal(AssignmentStatus.Ended, assignment.AssignmentStatus);
    }

    [Fact]
    public void TicketAssignment_End_FromEnded_Throws()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.End(ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => assignment.End(ValidTimestamp));
    }

    [Fact]
    public void TicketAssignment_End_FromCompletionSubmitted_Throws()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.Accept();
        assignment.MarkCompletionSubmitted();

        Assert.Throws<InvalidOperationException>(() => assignment.End(ValidTimestamp));
    }

    [Fact]
    public void TicketAssignment_ReturnForRework_FromCompletionSubmitted_Succeeds()
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);
        assignment.Accept();
        assignment.MarkCompletionSubmitted();

        assignment.ReturnForRework();

        Assert.Equal(AssignmentStatus.Accepted, assignment.AssignmentStatus);
    }

    [Theory]
    [InlineData(AssignmentStatus.Active)]
    [InlineData(AssignmentStatus.Accepted)]
    [InlineData(AssignmentStatus.Ended)]
    public void TicketAssignment_ReturnForRework_FromInvalidStatus_Throws(AssignmentStatus status)
    {
        var assignment = new TicketAssignment(ValidTicketId, ValidTechnicianProfileId,
            ValidUserId, ValidTimestamp);

        if (status == AssignmentStatus.Accepted)
            assignment.Accept();
        else if (status == AssignmentStatus.Ended)
            assignment.End(ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => assignment.ReturnForRework());
    }

    // ═══════════════════════════════════════════════════════════════════════
    // TicketCompletion — state guards (new)
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public void TicketCompletion_Verify_FromPending_Succeeds()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);

        completion.Verify(ValidUserId, ValidTimestamp, "Looks good.");

        Assert.Equal(CompletionVerificationStatus.Verified, completion.VerificationStatus);
        Assert.Equal(ValidUserId, completion.VerifiedByUserId);
        Assert.Equal(ValidTimestamp, completion.VerifiedAtUtc);
        Assert.Equal("Looks good.", completion.VerificationNotes);
    }

    [Fact]
    public void TicketCompletion_Verify_FromVerified_Throws()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        completion.Verify(ValidUserId, ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => completion.Verify(ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketCompletion_Verify_FromRejected_Throws()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        completion.Reject(ValidUserId, ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => completion.Verify(ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketCompletion_Reject_FromPending_Succeeds()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);

        completion.Reject(ValidUserId, ValidTimestamp, "Needs more work.");

        Assert.Equal(CompletionVerificationStatus.Rejected, completion.VerificationStatus);
        Assert.Equal(ValidUserId, completion.VerifiedByUserId);
        Assert.Equal("Needs more work.", completion.VerificationNotes);
    }

    [Fact]
    public void TicketCompletion_Reject_FromVerified_Throws()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        completion.Verify(ValidUserId, ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => completion.Reject(ValidUserId, ValidTimestamp));
    }

    [Fact]
    public void TicketCompletion_Reject_FromRejected_Throws()
    {
        var completion = new TicketCompletion(ValidTicketId, ValidTechnicianProfileId, ValidTimestamp);
        completion.Reject(ValidUserId, ValidTimestamp);

        Assert.Throws<InvalidOperationException>(() => completion.Reject(ValidUserId, ValidTimestamp));
    }
}

