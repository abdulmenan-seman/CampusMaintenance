using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record ChangePriorityRequest(TicketPriority Priority, string Reason);

