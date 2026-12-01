using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Stores file attachment metadata for a ticket.
/// Actual file content is stored in object storage; this entity tracks the reference.
/// </summary>
public sealed class TicketAttachment : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid UploadedByUserId { get; private set; }

    /// <summary>Nullable — set when the attachment belongs to a specific completion submission.</summary>
    public Guid? CompletionId { get; private set; }

    /// <summary>The object storage key or path used to retrieve the file.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    /// <summary>File size in bytes.</summary>
    public long FileSize { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketAttachment()
    {
    }

    public TicketAttachment(
        Guid ticketId,
        Guid uploadedByUserId,
        string storageKey,
        string fileName,
        string contentType,
        long fileSize,
        DateTimeOffset createdAtUtc,
        Guid? completionId = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (uploadedByUserId == Guid.Empty)
            throw new ArgumentException("UploadedBy user ID cannot be empty.", nameof(uploadedByUserId));

        if (completionId.HasValue && completionId.Value == Guid.Empty)
            throw new ArgumentException("Completion ID cannot be empty when provided.", nameof(completionId));

        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException("Storage key is required.", nameof(storageKey));

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));

        if (string.IsNullOrWhiteSpace(contentType))
            throw new ArgumentException("Content type is required.", nameof(contentType));

        if (fileSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(fileSize), "File size must be greater than zero.");

        TicketId = ticketId;
        UploadedByUserId = uploadedByUserId;
        CompletionId = completionId;
        StorageKey = storageKey.Trim();
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        FileSize = fileSize;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>
    /// Links this attachment to a completion submission as evidence (§4.16, §22.5).
    /// </summary>
    public void AttachToCompletion(Guid completionId)
    {
        if (completionId == Guid.Empty)
            throw new ArgumentException("Completion ID cannot be empty.", nameof(completionId));

        CompletionId = completionId;
    }
}

