using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.IntegrationTests.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FixMyCampus.IntegrationTests.Acceptance;

public class EndToEndCanonicalAcceptanceTests : IAsyncLifetime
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
    /// Executes Canonical Scenarios 1 through 12 (Spec §20.6, lines 2662-2673):
    /// 1. Student submits ticket.
    /// 2. Ticket appears in correct campus admin queue.
    /// 3. Admin approves ticket.
    /// 4. Admin sets priority.
    /// 5. System recommends eligible technicians.
    /// 6. Admin assigns technician.
    /// 7. Technician starts work.
    /// 8. Technician places ticket OnHold.
    /// 9. Technician resumes work.
    /// 10. Technician submits completion evidence.
    /// 11. Independent verifier approves completion.
    /// 12. Ticket becomes Resolved with timestamp.
    /// </summary>
    [Fact]
    public async Task CanonicalScenarios_1_Through_12_CompleteHappyPath_ExecutionAndIndependentVerification()
    {
        var ct = CancellationToken.None;

        // ── 1. A student submits a ticket ──
        var createRequest = new CreateTicketRequest(
            Title: "Burst pipe under science lab sink",
            Description: "Continuous water leak flooding lab floor. Emergency plumbing required.",
            CampusId: _fixture.CampusNorth.Id,
            BuildingId: _fixture.BuildingNorth.Id,
            Room: "101",
            CategoryId: _fixture.CategoryPlumbing.Id
        );

        var createdTicket = await _fixture.TicketService.CreateAsync(
            createRequest,
            _fixture.StudentNorthId.ToString(),
            ct);

        Assert.NotNull(createdTicket);
        Assert.Equal(TicketStatus.Submitted, createdTicket.Status);
        Assert.Equal(_fixture.CampusNorth.Id, createdTicket.CampusId);

        // ── 2. The ticket appears in the correct campus administrator queue ──
        var northAdminQueue = await _fixture.TicketService.GetAdminQueueAsync(
            new AdminTicketQueueQuery(CampusId: _fixture.CampusNorth.Id),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        Assert.Contains(northAdminQueue.Items, t => t.Id == createdTicket.Id);

        // Verify foreign campus admin queue does NOT see it
        var southAdminQueue = await _fixture.TicketService.GetAdminQueueAsync(
            new AdminTicketQueueQuery(CampusId: _fixture.CampusSouth.Id),
            _fixture.CampusAdminSouthId.ToString(),
            ct);

        Assert.DoesNotContain(southAdminQueue.Items, t => t.Id == createdTicket.Id);

        // ── 3. The administrator approves the ticket ──
        await _fixture.TicketService.ApproveAsync(createdTicket.Id, _fixture.CampusAdminNorthId.ToString(), ct);

        var approvedTicket = await _fixture.TicketService.GetByIdAsync(createdTicket.Id, ct);
        Assert.Equal(TicketStatus.Approved, approvedTicket.Status);

        // ── 4. The administrator sets its priority ──
        await _fixture.TicketService.ChangePriorityAsync(
            createdTicket.Id,
            new ChangePriorityRequest(TicketPriority.High, "Flooding risk requires urgent plumbing triage"),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        var highPriorityTicket = await _fixture.TicketService.GetByIdAsync(createdTicket.Id, ct);
        Assert.Equal(TicketPriority.High, highPriorityTicket.Priority);

        // ── 5. The system recommends eligible technicians ──
        var recommendations = await _fixture.RecommendationEngine.GetRecommendationsForTicketAsync(createdTicket.Id, ct);

        Assert.NotEmpty(recommendations);
        var recommendedTech = recommendations.FirstOrDefault(r => r.TechnicianProfileId == _fixture.TechnicianNorthProfile.Id);
        Assert.NotNull(recommendedTech);
        Assert.True(recommendedTech.MatchedSkillCount > 0);
        Assert.True(recommendedTech.IsCampusAuthorized);

        // ── 6. The administrator assigns a technician ──
        var assignment = await _fixture.TicketService.AssignTechnicianAsync(
            createdTicket.Id,
            new AssignTechnicianRequest(_fixture.TechnicianNorthProfile.Id, "Top certified plumber on North campus"),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        Assert.NotNull(assignment);
        var assignedTicket = await _fixture.TicketService.GetByIdAsync(createdTicket.Id, ct);
        Assert.Equal(TicketStatus.Assigned, assignedTicket.Status);

        // ── 7. The technician starts work ──
        var startedTicket = await _fixture.TicketService.StartWorkAsync(
            createdTicket.Id,
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        Assert.Equal(TicketStatus.InProgress, startedTicket.Status);

        // ── 8. The technician places the ticket OnHold ──
        var onHoldTicket = await _fixture.TicketService.PlaceOnHoldAsync(
            createdTicket.Id,
            new HoldTicketRequest("Awaiting replacement 2-inch copper pressure valve from warehouse"),
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        Assert.Equal(TicketStatus.OnHold, onHoldTicket.Status);

        // ── 9. The technician resumes work ──
        var resumedTicket = await _fixture.TicketService.ResumeWorkAsync(
            createdTicket.Id,
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        Assert.Equal(TicketStatus.InProgress, resumedTicket.Status);

        // ── 10. The technician submits completion evidence ──
        var completion = await _fixture.TicketService.SubmitCompletionAsync(
            createdTicket.Id,
            new SubmitCompletionRequest("Replaced ruptured shutoff valve, sealed joints, water line tested OK."),
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        Assert.NotNull(completion);
        Assert.Equal(CompletionVerificationStatus.Pending, completion.VerificationStatus);

        // ── 11. An independent verifier approves completion ──
        // Per Spec §10.2: Verifier must not be the assigned technician
        var verifiedCompletion = await _fixture.TicketService.VerifyCompletionAsync(
            createdTicket.Id,
            completion.Id,
            new VerifyCompletionRequest("Visual inspection confirmed leak fully stopped and water pressure nominal."),
            _fixture.IndependentVerifierId.ToString(),
            ct);

        Assert.NotNull(verifiedCompletion);
        Assert.Equal(CompletionVerificationStatus.Verified, verifiedCompletion.VerificationStatus);

        // ── 12. The ticket becomes Resolved ──
        var resolvedTicket = await _fixture.TicketService.GetByIdAsync(createdTicket.Id, ct);
        Assert.Equal(TicketStatus.Resolved, resolvedTicket.Status);
        Assert.NotNull(resolvedTicket.ResolvedAtUtc);
    }

    /// <summary>
    /// Executes Canonical Scenarios 13 through 16 (Spec §20.6, lines 2674-2677):
    /// 13. The reporter receives the appropriate notification (outbox message queued).
    /// 14. The reporter requests reopening.
    /// 15. The administrator approves reopening.
    /// 16. A new repair cycle requires new completion evidence.
    /// </summary>
    [Fact]
    public async Task CanonicalScenarios_13_Through_16_Notification_ReopenRequest_And_SecondaryRepairCycle()
    {
        var ct = CancellationToken.None;

        // Setup a resolved ticket
        var ticket = await CreateAndResolveSampleTicketAsync();
        Assert.Equal(TicketStatus.Resolved, ticket.Status);

        // ── 13. Reporter receives notification (Outbox event queued) ──
        var outboxMessages = await _fixture.Context.OutboxMessages.ToListAsync(ct);
        Assert.NotEmpty(outboxMessages);
        Assert.Contains(outboxMessages, m => m.EventType.Contains("Ticket") || m.PayloadJson.Contains(ticket.Id.ToString()));

        // ── 14. The reporter requests reopening ──
        await _fixture.TicketService.SubmitReopenRequestAsync(
            ticket.Id,
            new CreateReopenRequest("Water is still dripping slowly beneath the newly installed valve elbow."),
            _fixture.StudentNorthId.ToString(),
            ct);

        // ── 15. The administrator approves reopening ──
        await _fixture.TicketService.ReopenAsync(ticket.Id, _fixture.CampusAdminNorthId.ToString(), ct);

        var reopenedTicket = await _fixture.TicketService.GetByIdAsync(ticket.Id, ct);
        Assert.Equal(TicketStatus.Approved, reopenedTicket.Status);

        // Administrator assigns technician for Cycle 2
        await _fixture.TicketService.AssignTechnicianAsync(
            ticket.Id,
            new AssignTechnicianRequest(_fixture.TechnicianNorthProfile.Id, "Reassigned for secondary repair cycle"),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        // ── 16. A new repair cycle requires new completion evidence ──
        var completions = await _fixture.TicketService.GetCompletionsAsync(ticket.Id, ct);
        Assert.NotEmpty(completions);

        // Technician resumes and submits a fresh completion record for Cycle 2
        await _fixture.TicketService.StartWorkAsync(ticket.Id, _fixture.TechnicianNorthUserId.ToString(), ct);
        var secondCompletion = await _fixture.TicketService.SubmitCompletionAsync(
            ticket.Id,
            new SubmitCompletionRequest("Cycle 2: Applied additional Teflon tape and tightened flange bolt to 45 ft-lbs."),
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        Assert.NotEqual(completions[0].Id, secondCompletion.Id);

        // Independent verifier approves new completion
        await _fixture.TicketService.VerifyCompletionAsync(
            ticket.Id,
            secondCompletion.Id,
            new VerifyCompletionRequest("Cycle 2 inspection passed: zero seepage under max line pressure."),
            _fixture.IndependentVerifierId.ToString(),
            ct);

        var finalTicket = await _fixture.TicketService.GetByIdAsync(ticket.Id, ct);
        Assert.Equal(TicketStatus.Resolved, finalTicket.Status);
    }

    /// <summary>
    /// Executes Canonical Scenarios 17 & 18 (Spec §20.6, lines 2678-2679):
    /// 17. A duplicate report is identified and reviewed.
    /// 18. A duplicate decision preserves ticket history and links canonical root.
    /// </summary>
    [Fact]
    public async Task CanonicalScenarios_17_And_18_DuplicateDetection_Linking_And_AuditPreservation()
    {
        var ct = CancellationToken.None;

        // Create primary (canonical) ticket
        var primaryTicket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Leaking pipe in Science Hall 101",
                Description: "Water leak near south wall of Lab 101.",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        await _fixture.TicketService.ApproveAsync(primaryTicket.Id, _fixture.CampusAdminNorthId.ToString(), ct);

        // Create secondary duplicate ticket by a staff member
        var secondaryTicket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Water dripping under sink Lab 101",
                Description: "Noticeable leak under laboratory sink in Science Hall Room 101.",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StaffNorthId.ToString(),
            ct);

        // ── 17. Duplicate report is identified and reviewed ──
        var possibleDuplicates = await _fixture.TicketService.GetPossibleDuplicatesAsync(
            secondaryTicket.Id,
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        Assert.NotNull(possibleDuplicates);

        // ── 18. A duplicate decision preserves ticket history ──
        var decision = await _fixture.TicketService.ConfirmDuplicateAsync(
            secondaryTicket.Id,
            new ConfirmDuplicateRequest(primaryTicket.Id, "Duplicate report of the same burst pipe in Room 101."),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        Assert.NotNull(decision);
        Assert.Equal(primaryTicket.Id, decision.CanonicalTicketId);

        // Verify secondary ticket links to canonical root
        var updatedSecondary = await _fixture.TicketService.GetByIdAsync(secondaryTicket.Id, ct);
        Assert.Equal(primaryTicket.Id, updatedSecondary.DuplicateOfTicketId);

        // Verify complete history & audit trail preserved on secondary ticket
        var history = await _fixture.TicketService.GetHistoryAsync(secondaryTicket.Id, ct);
        Assert.NotEmpty(history);
        Assert.Contains(history, h => h.EventType.Contains("Duplicate") || h.Description?.Contains("Duplicate") == true);
    }

    /// <summary>
    /// Executes Canonical Scenarios 19 & 20 (Spec §20.6, lines 2680-2681):
    /// 19. A technician from another campus is rejected when unauthorized (§4.1, §10.2).
    /// 20. A Central Administrator coordinates authorized cross-campus support.
    /// </summary>
    [Fact]
    public async Task CanonicalScenarios_19_And_20_CrossCampusUnauthorizedRejection_And_CentralAdminCoordination()
    {
        var ct = CancellationToken.None;

        // Create ticket at North campus
        var northTicket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Critical HVAC failure in Science Hall",
                Description: "Chiller unit offline, lab temperature rising rapidly.",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        await _fixture.TicketService.ApproveAsync(northTicket.Id, _fixture.CampusAdminNorthId.ToString(), ct);

        // ── 19. Technician from South campus is rejected when unauthorized at North campus ──
        // TechnicianSouthProfile is authorized ONLY on South campus
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await _fixture.TicketService.AssignTechnicianAsync(
                northTicket.Id,
                new AssignTechnicianRequest(_fixture.TechnicianSouthProfile.Id, "Attempting unauthorized cross-campus dispatch"),
                _fixture.CampusAdminNorthId.ToString(),
                ct);
        });

        // ── 20. Central Administrator coordinates authorized cross-campus support ──
        // Central Admin grants TechnicianSouth trade authorization at North campus
        _fixture.Context.TechnicianCampuses.Add(
            new TechnicianCampus(
                _fixture.TechnicianSouthProfile.Id,
                _fixture.CampusNorth.Id,
                _fixture.CentralAdminId,
                DateTimeOffset.UtcNow));
        await _fixture.Context.SaveChangesAsync(ct);

        // Now cross-campus assignment succeeds under Central Coordinator authorization!
        var assignment = await _fixture.TicketService.AssignTechnicianAsync(
            northTicket.Id,
            new AssignTechnicianRequest(_fixture.TechnicianSouthProfile.Id, "Authorized cross-campus mutual aid dispatch"),
            _fixture.CentralAdminId.ToString(),
            ct);

        Assert.NotNull(assignment);
        Assert.Equal(_fixture.TechnicianSouthProfile.Id, assignment.TechnicianProfileId);

        var assignedTicket = await _fixture.TicketService.GetByIdAsync(northTicket.Id, ct);
        Assert.Equal(TicketStatus.Assigned, assignedTicket.Status);
    }

    private async Task<TicketDetailsDto> CreateAndResolveSampleTicketAsync()
    {
        var ct = CancellationToken.None;

        var ticket = await _fixture.TicketService.CreateAsync(
            new CreateTicketRequest(
                Title: "Minor radiator leak",
                Description: "Slow radiator drip in Lab 101",
                CampusId: _fixture.CampusNorth.Id,
                BuildingId: _fixture.BuildingNorth.Id,
                Room: "101",
                CategoryId: _fixture.CategoryPlumbing.Id),
            _fixture.StudentNorthId.ToString(),
            ct);

        await _fixture.TicketService.ApproveAsync(ticket.Id, _fixture.CampusAdminNorthId.ToString(), ct);
        await _fixture.TicketService.AssignTechnicianAsync(
            ticket.Id,
            new AssignTechnicianRequest(_fixture.TechnicianNorthProfile.Id, "Assign plumber"),
            _fixture.CampusAdminNorthId.ToString(),
            ct);

        await _fixture.TicketService.StartWorkAsync(ticket.Id, _fixture.TechnicianNorthUserId.ToString(), ct);
        var completion = await _fixture.TicketService.SubmitCompletionAsync(
            ticket.Id,
            new SubmitCompletionRequest("Radiator valve tightened."),
            _fixture.TechnicianNorthUserId.ToString(),
            ct);

        await _fixture.TicketService.VerifyCompletionAsync(
            ticket.Id,
            completion.Id,
            new VerifyCompletionRequest("Verified dry."),
            _fixture.IndependentVerifierId.ToString(),
            ct);

        return await _fixture.TicketService.GetByIdAsync(ticket.Id, ct);
    }
}
