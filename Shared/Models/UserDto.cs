namespace Shared.Models;

public record UserDto(
    string Id,
    string? FirstName,
    string? LastName,
    string? Email,
    bool TwoFactorEnabled,
    DateTime? CreatedAt
)
{
    // Adding this allows frameworks and curly brace initializers {} to work seamlessly
    public UserDto() : this(default!, default, default, default, default, default) { }
}
