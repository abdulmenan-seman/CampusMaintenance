namespace FixMyCampus.Domain.Enums;

/// <summary>
/// The decision made during duplicate ticket review.
/// </summary>
public enum DuplicateDecision
{
    /// <summary>The ticket is confirmed to be a duplicate of the canonical ticket.</summary>
    Confirmed = 1,

    /// <summary>The duplicate suggestion was reviewed and dismissed.</summary>
    Dismissed = 2,
}

