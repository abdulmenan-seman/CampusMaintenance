namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Verification status for a technician's completion submission.
/// </summary>
public enum CompletionVerificationStatus
{
    /// <summary>Submitted and awaiting administrator verification.</summary>
    Pending = 1,

    /// <summary>Completion has been verified and approved.</summary>
    Verified = 2,

    /// <summary>Completion was rejected; further work is required.</summary>
    Rejected = 3,
}

