namespace FixMyCampus.Application.DTOs.Tickets;

public record TicketAttachmentDto(
    Guid Id,
    Guid TicketId,
    Guid UploadedByUserId,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset CreatedAtUtc);

