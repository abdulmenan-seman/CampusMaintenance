namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Represents the distinct lifecycle events that trigger notifications.
/// Fully aligned with System Specification §6.2.
/// </summary>
public enum NotificationType
{
    TicketSubmitted = 1,
    TicketApproved = 2,
    TicketRejected = 3,
    PriorityChanged = 4,
    DuplicateConfirmed = 5,
    TechnicianAssigned = 6,
    TechnicianReassigned = 7,
    WorkStarted = 8,
    WorkPlacedOnHold = 9,
    WorkResumed = 10,
    CompletionSubmitted = 11,
    ReturnedForRework = 12,
    TicketResolved = 13,
    ReopenRequestSubmitted = 14,
    TicketReopened = 15,
    SlaWarning = 16,
    SlaBreached = 17,
    ReopenRequestRejected = 18,
    CentralSupportRequested = 19
}
