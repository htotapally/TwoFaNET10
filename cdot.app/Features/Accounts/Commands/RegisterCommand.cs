using MediatR;

namespace cdotapp.Features.Accounts.Commands
{
    // MediatR expects an IRequest wrapper defining what type of result it returns
    public record RegisterCommand(
        string Email,
        string Password,
        string FirstName,
        string LastName) : IRequest<RegisterResultDto>;

    public record RegisterResultDto(bool Success, string? Email, string[]? Errors, string Message);
}
