using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Shared.Models;

namespace TwoFaNET10.Components.Pages
{
    public partial class Home : ComponentBase
    {
        [Inject]
        protected AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

        [Inject]
        protected NavigationManager Navigation { get; set; } = default!;

        [Inject]
        protected Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> UserManager { get; set; } = default!;

        protected string CurrentUserFirstName { get; set; } = "User";
        protected string CurrentUserLastName { get; set; } = "";
        protected string CurrentUserEmail { get; set; } = string.Empty;
        protected DateTime CurrentUserCreatedAt { get; set; } = DateTime.UtcNow;

        // ⬇️ 1. ADD THIS BULLETPROOF STATE TRACKER FLAG
        protected bool IsUserAuthenticated { get; set; } = false;

        protected override async Task OnInitializedAsync()
        {
            if (AuthStateProvider == null) return;

            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            var userPrincipal = authState.User;

            if (userPrincipal.Identity is { IsAuthenticated: true })
            {
                var user = await UserManager.FindByNameAsync(userPrincipal.Identity.Name!);
                if (user != null)
                {
                    IsUserAuthenticated = true; // 👈 2. SET TO TRUE ONLY ON SUCCESS
                    CurrentUserFirstName = user.FirstName ?? "User";
                    CurrentUserLastName = user.LastName ?? "";
                    CurrentUserEmail = user.Email ?? string.Empty;
                    CurrentUserCreatedAt = user.CreatedAt;
                }
            }
        }

        protected void NavigateTo2FA() => Navigation.NavigateTo("/setup-2fa");
        protected void NavigateToPasskeys() => Navigation.NavigateTo("/manage-passkeys");
    }
}
