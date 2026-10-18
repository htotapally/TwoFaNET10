using Shared.Models;

using Shared.Models.Register;

namespace Shared.Services.Api
{
    public interface IAccountService
    {
        Task<RegisterResultDto> RegisterUserAsync(RegisterModel model);

        Task<List<UserDto>> GetRegisteredUsersAsync();
    }

}
