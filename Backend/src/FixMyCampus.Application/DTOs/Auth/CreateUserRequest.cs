namespace FixMyCampus.Application.DTOs.Auth;

public record CreateUserRequest(
    string FirstName,
    string LastName,
    string Email,
    string UniversityId,
    string? Password = null,
    string Role = "Student",
    string? Department = null
);

