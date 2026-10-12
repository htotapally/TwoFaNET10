using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using Shared.Models;

namespace cdotapp.Features.Accounts.Commands;

public class RegisterCommandHandler(
    UserManager<ApplicationUser> userManager,
    ILogger<RegisterCommandHandler> logger)
    : IRequestHandler<RegisterCommand, RegisterResultDto>
{
    public async Task<RegisterResultDto> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (result.Succeeded)
        {
            logger.LogInformation("New user registered via Command: {Email}", request.Email);
            return new RegisterResultDto(true, request.Email, null, "User registered successfully.");
        }

        var errors = result.Errors.Select(x => x.Description).ToArray();
        return new RegisterResultDto(false, null, errors, "Registration failed.");
    }
}
