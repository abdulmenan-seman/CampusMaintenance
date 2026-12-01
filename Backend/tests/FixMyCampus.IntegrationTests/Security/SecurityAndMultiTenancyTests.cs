using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.DTOs.UserCampusAccess;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.IntegrationTests.Common;
using Xunit;

namespace FixMyCampus.IntegrationTests.Security;

public class SecurityAndMultiTenancyTests : IAsyncLifetime
{
    private readonly IntegrationTestFixture _fixture = new();

    public async Task InitializeAsync()
    {
        await _fixture.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        _fixture.Dispose();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Verifies Spec §3.2 & §4.1: Cross-campus isolation prevents a Campus Admin
    /// of Campus South from reviewing, approving, or triaging tickets belonging to Campus North.
    /// </summary>
    [Fact]
    public async Task CrossCampus_CampusAdmin_CannotTriageForeignCampusTicket()
    {
        var ct = CancellationToken.None;

        var northTicket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Leaking faucet in North Science Hall",
                Description: "Steady drip in Chemistry Lab",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        // CampusAdminSouth attempting to approve North ticket must throw unauthorized / forbidden
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.ApproveAsync(
                northTicket.Id,
                _fixture.CampusAdminSouthId.ToString(),
                ct);
        });

        // CampusAdminSouth attempting to assign technician to North ticket must throw
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.AssignTechnicianAsync(
                northTicket.Id,
                new AssignTechnicianRequest(_fixture.TechnicianSouthProfile.Id, "Unauthorized dispatch"),
                _fixture.CampusAdminSouthId.ToString(),
                ct);
        });
    }

    /// <summary>
    /// Verifies Spec §10.2: Independent Verification Rule.
    /// The technician who executed the repair MUST NOT be permitted to verify or approve their own completion submission.
    /// </summary>
    [Fact]
    public async Task IndependentVerification_AssignedTechnician_CannotVerifyOwnCompletion()
    {
        var ct = CancellationToken.None;

        var ticket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Sink pipe clog in Science Hall",
                Description: "Lab sink drainage blocked",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        await _fixture.TicketService.ApproveAsync(ticket.Id, _fixture.CampusAdminNorthId.ToString(), ct);
        await _fixture.TicketService.AssignTechnicianAsync(
            ticket.Id,
            new AssignTechnicianRequest(_fixture.TechnicianNorthProfile.Id, "Assign North plumber"),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        await _fixture.TicketService.StartWorkAsync(ticket.Id, _fixture.TechnicianNorthUserId.ToString(), ct);
        var completion = await _fixture.TicketService.SubmitCompletionAsync(
            ticket.Id,
            new SubmitCompletionRequest("Cleared sink pipe obstruction."),
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        // Even if technician holds campus administrator privileges, self-verification MUST be blocked (§10.2)
        _fixture.Context.UserCampusAccesses.Add(
            new UserCampusAccess(
                _fixture.TechnicianNorthUserId,
                _fixture.CampusNorth.Id,
                CampusAccessType.CampusAdmin,
                _fixture.SystemAdminId,
                DateTimeOffset.UtcNow));
        await _fixture.Context.SaveChangesAsync(ct);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await _fixture.TicketService.VerifyCompletionAsync(
                ticket.Id,
                completion.Id,
                new VerifyCompletionRequest("Self verification attempt"),
                _fixture.TechnicianNorthUserId.ToString(),
                ct);
        });

        Assert.Contains("Technician cannot verify their own completion", ex.Message);
    }

    /// <summary>
    /// Verifies Spec §2.1 & §20.5: Privilege escalation defense.
    /// A student or standard staff member cannot invoke administrative triage or dispatch actions.
    /// </summary>
    [Fact]
    public async Task PrivilegeEscalation_StudentCannotApproveOrAssignTechnician()
    {
        var ct = CancellationToken.None;

        var ticket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Broken restroom stall door",
                Description: "Stall latch detached in Science Hall 1st floor",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "Restroom A",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        // Student attempting to approve ticket must throw
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.ApproveAsync(
                ticket.Id,
                _fixture.StudentNorthId.ToString(),
                ct);
        });

        // Student attempting to change priority must throw
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.ChangePriorityAsync(
                ticket.Id,
                new ChangePriorityRequest(TicketPriority.Critical, "Escalating my own ticket"),
                _fixture.StudentNorthId.ToString(),
                ct);
        });

        // Student attempting to assign technician must throw
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.AssignTechnicianAsync(
                ticket.Id,
                new AssignTechnicianRequest(_fixture.TechnicianNorthProfile.Id, "Student dispatch attempt"),
                _fixture.StudentNorthId.ToString(),
                ct);
        });
    }

    /// <summary>
    /// Verifies Spec §6.1 & §20.3: File attachment upload, storage abstraction,
    /// and download integrity.
    /// </summary>
    [Fact]
    public async Task AttachmentSecurity_SaveAndRetrieveAttachmentStream_MaintainsIntegrity()
    {
        var ct = CancellationToken.None;

        var ticket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Water leak behind wall",
                Description: "Moisture detected behind wall drywall",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        var fileBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 }; // JPEG header
        using var stream = new MemoryStream(fileBytes);

        var attachment = await _fixture.TicketService.AddAttachmentAsync(
            ticket.Id,
            stream,
            "leak_photo.jpg",
            "image/jpeg",
            fileBytes.Length,
            _fixture.StudentNorthId.ToString(),
            ct);

        Assert.NotNull(attachment);
        Assert.Equal("leak_photo.jpg", attachment.FileName);
        Assert.Equal("image/jpeg", attachment.ContentType);

        // Download attachment stream and verify byte integrity
        var (downloadStream, contentType, fileName) = await _fixture.TicketService.DownloadAttachmentAsync(attachment.Id, ct);
        using var memoryStream = new MemoryStream();
        await downloadStream.CopyToAsync(memoryStream, ct);

        Assert.Equal("image/jpeg", contentType);
        Assert.Equal("leak_photo.jpg", fileName);
        Assert.Equal(fileBytes, memoryStream.ToArray());
    }

    /// <summary>
    /// Verifies Spec §13.7: User Campus Access Grants & Revocation.
    /// Granting a user access to a second campus enables access, while revoking removes access immediately.
    /// </summary>
    [Fact]
    public async Task MultiTenancy_UserCampusAccessGrantAndRevoke_EnforcesAccessBoundaries()
    {
        var ct = CancellationToken.None;

        var tempUserId = Guid.NewGuid();

        // 1. Initially user has no campus grants
        var initialGrants = await _fixture.CampusAccessService.GetByUserAsync(tempUserId.ToString(), 1, 10, ct);
        Assert.Empty(initialGrants.Items);

        // 2. System Admin grants user CampusAdmin role on Campus North
        var grantNorth = await _fixture.CampusAccessService.GrantAsync(
            new GrantCampusAccessRequest(tempUserId, _fixture.CampusNorth.Id, CampusAccessType.CampusAdmin),
            _fixture.SystemAdminId.ToString(),
            ct);

        Assert.NotNull(grantNorth);
        Assert.Equal(_fixture.CampusNorth.Id, grantNorth.CampusId);
        Assert.Equal(CampusAccessType.CampusAdmin, grantNorth.AccessType);

        // 3. System Admin grants user Staff role on Campus South (multi-campus access)
        var grantSouth = await _fixture.CampusAccessService.GrantAsync(
            new GrantCampusAccessRequest(tempUserId, _fixture.CampusSouth.Id, CampusAccessType.Staff),
            _fixture.SystemAdminId.ToString(),
            ct);

        var activeGrants = await _fixture.CampusAccessService.GetByUserAsync(tempUserId.ToString(), 1, 10, ct);
        Assert.Equal(2, activeGrants.TotalCount);

        // 4. Revoke Campus North access
        await _fixture.CampusAccessService.RevokeAsync(grantNorth.Id, _fixture.SystemAdminId.ToString(), ct);

        var remainingGrants = await _fixture.CampusAccessService.GetByUserAsync(tempUserId.ToString(), 1, 10, ct);
        Assert.Equal(2, remainingGrants.TotalCount);
        Assert.Equal(1, remainingGrants.Items.Count(i => i.IsActive));
        var northGrant = remainingGrants.Items.First(i => i.CampusId == _fixture.CampusNorth.Id);
        Assert.False(northGrant.IsActive);
        Assert.NotNull(northGrant.RevokedAtUtc);

        var southGrant = remainingGrants.Items.First(i => i.CampusId == _fixture.CampusSouth.Id);
        Assert.True(southGrant.IsActive);
        Assert.Null(southGrant.RevokedAtUtc);
    }
}
