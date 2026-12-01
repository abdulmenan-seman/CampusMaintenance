namespace FixMyCampus.Domain.Common;

/// <summary>
/// Root base class for all domain entities.
/// Provides a stable, time-ordered identity using Guid v7.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Time-ordered UUID (v7). Monotonically increasing, which prevents
    /// B-tree index fragmentation in PostgreSQL compared to random Guid.NewGuid().
    /// </summary>
    public Guid Id { get; protected set; }

    protected BaseEntity()
    {
        Id = Guid.CreateVersion7();
    }
}

