using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Auth;

public record UserInfoDto(
    string             Id,
    string             FirstName,
    string             LastName,
    string             Email,
    string             UniversityId,
    string?            Department,
    AccountStatus      AccountStatus,
    DateTimeOffset     CreatedAt,
    IReadOnlyList<string> Roles
);

