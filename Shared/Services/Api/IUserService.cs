using Shared.Models;

namespace Shared.Services.Api
{
    /// <summary>
    /// Exposes read-only user query endpoints globally across all solution modules.
    /// </summary>
    public interface IUserService
    {
        Task<List<UserDto>> GetRegisteredUsersAsync();
    }
}
