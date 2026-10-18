using Infrastructure.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Shared.Models;
using Shared.Models.Register;
using Shared.Services.Api;

namespace cdotweb.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly ILogger<AccountService> _logger;

        private readonly ApplicationDbContext _dbContext;

        public AccountService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext dbContext,
            ILogger<AccountService> logger)
        {
            _userManager = userManager;
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<RegisterResultDto> RegisterUserAsync(RegisterModel model)
        {
            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                CreatedAt = DateTime.UtcNow
            };

            // Execute database creation directly against your SQL tracking tables
            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                _logger.LogInformation("New user registered via direct Service: {Email}", model.Email);
                return new RegisterResultDto(true, model.Email, null, "User registered successfully.");
            }

            var errors = result.Errors.Select(x => x.Description).ToArray();
            return new RegisterResultDto(false, null, errors, "Registration failed.");
        }

        public async Task<List<UserDto>> GetRegisteredUsersAsync()
        {
            return await _dbContext.Users
                .AsNoTracking() // 🚀 Keeps memory footprint near zero for read-only listings!
                .Select(u => new UserDto(
                    u.Id,                        // 1. Id (string)
                    u.FirstName,                 // 2. FirstName (string?)
                    u.LastName,                  // 3. LastName (string?)
                    u.Email,                     // 4. Email (string?)
                    u.TwoFactorEnabled,          // 5. TwoFactorEnabled (bool)
                    DateTime.UtcNow              // 6. CreatedAt (DateTime?)
                ))
                .ToListAsync(); //
        }
    }
}