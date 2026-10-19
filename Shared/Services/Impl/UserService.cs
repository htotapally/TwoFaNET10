using Microsoft.EntityFrameworkCore;

using Shared.Models;
using Shared.Services.Api;

namespace Shared.Services.Impl
{
    public class UserService : IUserService
    {
        private readonly Infrastructure.Data.ApplicationDbContext _dbContext;

        public UserService(Infrastructure.Data.ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<UserDto>> GetRegisteredUsersAsync()
        {
            return await _dbContext.UserEntities
                .AsNoTracking()
                .Select(u => new UserDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.TwoFactorEnabled,
                    DateTime.UtcNow
                ))
                .ToListAsync();
        }
    }
}
