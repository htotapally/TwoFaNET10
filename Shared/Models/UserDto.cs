namespace Shared.Models;

public record UserDto(
    string Id,
    string? FirstName,
    string? LastName,
    string? Email,
    bool TwoFactorEnabled,
    DateTime? CreatedAt
);
