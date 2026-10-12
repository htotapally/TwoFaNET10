using System.Security.Claims;

using MediatR;

namespace cdotapp.Features.Accounts.Queries;

public record Get2FaUriQuery(ClaimsPrincipal UserClaims) : IRequest<TwoFactorUriResultDto>;

public record TwoFactorUriResultDto(bool IsAuthorized, string? QrUri, string? Secret);
