using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record CreateCommentRequest(
    string Content,
    CommentVisibility Visibility = CommentVisibility.Public);

