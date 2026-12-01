using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class UserCampusAccessTests
{
    // ── Shared valid test data ──────────────────────────────────────────────
    private static readonly Guid ValidUserId = Guid.NewGuid();
    private static readonly Guid ValidCampusId = Guid.NewGuid();
    private static readonly Guid ValidGrantedBy = Guid.NewGuid();
    private static readonly DateTimeOffset ValidGrantedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static UserCampusAccess CreateValid() =>
        new(ValidUserId, ValidCampusId, CampusAccessType.Staff, ValidGrantedBy, ValidGrantedAt);

    // ── 1. Construction ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ValidInputs_CreatesActiveGrant()
    {
        var access = CreateValid();

        Assert.Equal(ValidUserId, access.UserId);
        Assert.Equal(ValidCampusId, access.CampusId);
        Assert.Equal(CampusAccessType.Staff, access.AccessType);
        Assert.Equal(ValidGrantedBy, access.GrantedByUserId);
        Assert.Equal(ValidGrantedAt, access.GrantedAtUtc);
        Assert.True(access.IsActive);
        Assert.Null(access.RevokedAtUtc);
    }

    [Fact]
    public void Constructor_AssignsNonEmptyId()
    {
        var access = CreateValid();

        Assert.NotEqual(Guid.Empty, access.Id);
    }

    [Fact]
    public void Constructor_EmptyUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserCampusAccess(Guid.Empty, ValidCampusId, CampusAccessType.Staff, ValidGrantedBy, ValidGrantedAt));
    }

    [Fact]
    public void Constructor_EmptyCampusId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserCampusAccess(ValidUserId, Guid.Empty, CampusAccessType.Staff, ValidGrantedBy, ValidGrantedAt));
    }

    [Fact]
    public void Constructor_EmptyGrantedByUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserCampusAccess(ValidUserId, ValidCampusId, CampusAccessType.Staff, Guid.Empty, ValidGrantedAt));
    }

    [Fact]
    public void Constructor_InvalidAccessType_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserCampusAccess(ValidUserId, ValidCampusId, (CampusAccessType)99, ValidGrantedBy, ValidGrantedAt));
    }

    [Theory]
    [InlineData(CampusAccessType.CampusAdmin)]
    [InlineData(CampusAccessType.Staff)]
    [InlineData(CampusAccessType.Student)]
    public void Constructor_AllValidAccessTypes_AreAccepted(CampusAccessType accessType)
    {
        var access = new UserCampusAccess(ValidUserId, ValidCampusId, accessType, ValidGrantedBy, ValidGrantedAt);

        Assert.Equal(accessType, access.AccessType);
    }

    // ── 2. Audit timestamps ─────────────────────────────────────────────────

    [Fact]
    public void Constructor_CreatedAt_IsDefaultBeforePersistence()
    {
        Assert.Equal(default, CreateValid().CreatedAt);
    }

    [Fact]
    public void Constructor_UpdatedAt_IsNullBeforePersistence()
    {
        Assert.Null(CreateValid().UpdatedAt);
    }

    // ── 3. Revoke ───────────────────────────────────────────────────────────

    [Fact]
    public void Revoke_ActiveGrant_SetsInactiveAndRevokedAt()
    {
        var access = CreateValid();
        var revokedAt = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        access.Revoke(revokedAt);

        Assert.False(access.IsActive);
        Assert.Equal(revokedAt, access.RevokedAtUtc);
    }

    [Fact]
    public void Revoke_AlreadyRevokedGrant_IsNoOp()
    {
        var access = CreateValid();
        var firstRevoke = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var secondRevoke = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        access.Revoke(firstRevoke);

        access.Revoke(secondRevoke);

        // RevokedAtUtc should remain from the first revocation
        Assert.Equal(firstRevoke, access.RevokedAtUtc);
    }

    // ── 4. Reactivate ───────────────────────────────────────────────────────

    [Fact]
    public void Reactivate_RevokedGrant_SetsActiveAndClearsRevokedAt()
    {
        var access = CreateValid();
        access.Revoke(ValidGrantedAt.AddMonths(1));

        access.Reactivate();

        Assert.True(access.IsActive);
        Assert.Null(access.RevokedAtUtc);
    }
}

