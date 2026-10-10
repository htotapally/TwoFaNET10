using MediatR;
using System.Security.Claims;

namespace TwoFaNET10.Features.Accounts.Queries;

public record Get2FaUriQuery(ClaimsPrincipal UserClaims) : IRequest<TwoFactorUriResultDto>;

public record TwoFactorUriResultDto(bool IsAuthorized, string? QrUri, string? Secret);
