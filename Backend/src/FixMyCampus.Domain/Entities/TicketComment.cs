using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// A comment on a ticket, with controlled visibility.
/// </summary>
public sealed class TicketComment : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid AuthorUserId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public CommentVisibility Visibility { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketComment()
    {
    }

    public TicketComment(
        Guid ticketId,
        Guid authorUserId,
        string content,
        CommentVisibility visibility,
        DateTimeOffset createdAtUtc)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (authorUserId == Guid.Empty)
            throw new ArgumentException("Author user ID cannot be empty.", nameof(authorUserId));

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Comment content is required.", nameof(content));

        if (!Enum.IsDefined(visibility))
            throw new ArgumentException("Invalid comment visibility.", nameof(visibility));

        TicketId = ticketId;
        AuthorUserId = authorUserId;
        Content = content.Trim();
        Visibility = visibility;
        CreatedAtUtc = createdAtUtc;
    }
}

