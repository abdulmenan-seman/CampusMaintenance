using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Records maintenance work activity details for a ticket.
/// </summary>
public sealed class WorkLog : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid TechnicianProfileId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    /// <summary>Optional time spent in minutes.</summary>
    public int? TimeSpentMinutes { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private WorkLog()
    {
    }

    public WorkLog(
        Guid ticketId,
        Guid technicianProfileId,
        string description,
        DateTimeOffset createdAtUtc,
        int? timeSpentMinutes = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (technicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(technicianProfileId));

        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        if (timeSpentMinutes.HasValue && timeSpentMinutes.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(timeSpentMinutes), "Time spent must be a positive number of minutes.");

        TicketId = ticketId;
        TechnicianProfileId = technicianProfileId;
        Description = description.Trim();
        CreatedAtUtc = createdAtUtc;
        TimeSpentMinutes = timeSpentMinutes;
    }
}

