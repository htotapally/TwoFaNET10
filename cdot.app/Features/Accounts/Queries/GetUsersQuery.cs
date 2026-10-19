using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotapp.Features.Accounts.Queries;

[AuthorizePolicy("CanViewUsers")]
public record GetUsersQuery : IRequest<List<UserDto>>;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserDto>>
{
    private readonly ApplicationDbContext _dbContext;

    public GetUsersQueryHandler(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        return await _dbContext.UserEntities
            .AsNoTracking()
            .Select(u => new UserDto(
                u.Id,                        // 1. Id (string)
                u.FirstName,                 // 2. FirstName (string?)
                u.LastName,                  // 3. LastName (string?)
                u.Email,                     // 4. Email (string?)
                u.TwoFactorEnabled,          // 5. TwoFactorEnabled (bool)
                DateTime.UtcNow                  // 6. CreatedAt (DateTime?)
            ))
            .ToListAsync(cancellationToken);
    }

}
