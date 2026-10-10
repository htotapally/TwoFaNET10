using MediatR;
using Microsoft.EntityFrameworkCore;
using TwoFaNET10.Data;
using TwoFaNET10.Shared.Models;

namespace TwoFaNET10.Features.Accounts.Queries;

// The Query message definition
public record GetUsersQuery : IRequest<List<UserDto>>;

// The concrete DB handler execution unit
public class GetUsersQueryHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetUsersQuery, List<UserDto>>
{
    public async Task<List<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        return await dbContext.Users
            .AsNoTracking() // ⚡ Performance optimization for read-only tables
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new UserDto(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                u.TwoFactorEnabled,
                u.CreatedAt
            ))
            .ToListAsync(cancellationToken);
    }
}
