using System.Security.Claims;

using CdotOrData.Entities;

namespace Infrastructure
{
    // Inherit from the 2-parameter signature because ApplicationUser derives from IdentityUser<string>
    public class CustomUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
    {
        public CustomUserClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager, // Required by framework base class
            IOptions<IdentityOptions> optionsAccessor) // Generic brackets are perfectly resolved now!
            : base(userManager, roleManager, optionsAccessor)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            // Securely maps custom fields directly out of your CdotOrData class definition
            identity.AddClaim(new Claim("FullName", $"{user.FirstName} {user.LastName}"));

            return identity;
        }
    }
}
