namespace FixMyCampus.Domain.Common;

/// <summary>
/// Extends BaseEntity with audit timestamps.
/// Timestamps are set automatically by ApplicationDbContext.SaveChangesAsync —
/// domain entities never set them directly (not an infrastructure concern).
/// EF Core sets the values via the property setters using its internal reflection.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    /// <summary>When this entity was first persisted.</summary>
    public DateTimeOffset CreatedAt { get; protected set; }

    /// <summary>
    /// When this entity was last modified.
    /// Null if the entity has never been updated after creation.
    /// </summary>
    public DateTimeOffset? UpdatedAt { get; protected set; }
}
