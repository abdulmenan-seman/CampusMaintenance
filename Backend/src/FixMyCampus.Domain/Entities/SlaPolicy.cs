using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Configurable SLA response and resolution targets based on priority, category, and campus (Spec §7.2 & §11.4 L1872).
/// </summary>
public sealed class SlaPolicy : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;

    public TicketPriority Priority { get; private set; }

    public Guid? CategoryId { get; private set; }

    public Guid? CampusId { get; private set; }

    /// <summary>
    /// Target hours from ticket creation to initial administrative response or assignment.
    /// </summary>
    public int ResponseTargetHours { get; private set; }

    /// <summary>
    /// Target hours from ticket creation to verified resolution.
    /// </summary>
    public int ResolutionTargetHours { get; private set; }

    /// <summary>
    /// Percentage threshold (e.g. 75 or 80) of target time after which a warning alert is triggered.
    /// </summary>
    public int WarningThresholdPercentage { get; private set; }

    public bool IsActive { get; private set; }

    // Parameterless constructor for EF Core
    private SlaPolicy()
    {
    }

    public SlaPolicy(
        string name,
        TicketPriority priority,
        int responseTargetHours,
        int resolutionTargetHours,
        int warningThresholdPercentage = 75,
        Guid? categoryId = null,
        Guid? campusId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (responseTargetHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(responseTargetHours), "Response target hours must be greater than zero.");

        if (resolutionTargetHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(resolutionTargetHours), "Resolution target hours must be greater than zero.");

        if (warningThresholdPercentage is <= 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(warningThresholdPercentage), "Warning threshold must be between 1 and 100 percent.");

        Name = name.Trim();
        Priority = priority;
        ResponseTargetHours = responseTargetHours;
        ResolutionTargetHours = resolutionTargetHours;
        WarningThresholdPercentage = warningThresholdPercentage;
        CategoryId = categoryId;
        CampusId = campusId;
        IsActive = true;
    }

    public void Update(
        string name,
        int responseTargetHours,
        int resolutionTargetHours,
        int warningThresholdPercentage,
        Guid? categoryId = null,
        Guid? campusId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (responseTargetHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(responseTargetHours), "Response target hours must be greater than zero.");

        if (resolutionTargetHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(resolutionTargetHours), "Resolution target hours must be greater than zero.");

        if (warningThresholdPercentage is <= 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(warningThresholdPercentage), "Warning threshold must be between 1 and 100 percent.");

        Name = name.Trim();
        ResponseTargetHours = responseTargetHours;
        ResolutionTargetHours = resolutionTargetHours;
        WarningThresholdPercentage = warningThresholdPercentage;
        CategoryId = categoryId;
        CampusId = campusId;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
