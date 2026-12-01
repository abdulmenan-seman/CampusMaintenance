namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Visibility scope for a ticket comment.
/// </summary>
public enum CommentVisibility
{
    /// <summary>Visible to the reporter and all authorized staff.</summary>
    Public = 1,

    /// <summary>Visible only to administrators and technicians.</summary>
    Internal = 2,
}

