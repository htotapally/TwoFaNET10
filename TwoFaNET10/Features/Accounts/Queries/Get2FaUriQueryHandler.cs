using MediatR;
using Microsoft.AspNetCore.Identity;
using TwoFaNET10.Models;

namespace TwoFaNET10.Features.Accounts.Queries;

public class Get2FaUriQueryHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<Get2FaUriQuery, TwoFactorUriResultDto>
{
    public async Task<TwoFactorUriResultDto> Handle(Get2FaUriQuery request, CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(request.UserClaims);
        if (user == null)
            return new TwoFactorUriResultDto(false, null, null);

        var key = await userManager.GetAuthenticatorKeyAsync(user);

        if (string.IsNullOrEmpty(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        var uri = $"otpauth://totp/TwoFaNET10:{user.Email}?secret={key}&issuer=TwoFaNET10&digits=6";

        return new TwoFactorUriResultDto(true, uri, key);
    }
}
