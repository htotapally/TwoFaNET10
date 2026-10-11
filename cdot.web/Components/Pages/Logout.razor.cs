using Microsoft.AspNetCore.Components;

using Shared.Models; // 👈 Safely resolves your custom application user entity

namespace TwoFaNET10.Components.Pages
{
    public partial class Logout : ComponentBase
    {
        [Inject]
        protected Microsoft.AspNetCore.Identity.SignInManager<ApplicationUser> SignInManager { get; set; } = default!;

        protected override void OnInitialized()
        {
            // Clear cookies synchronously during the initial HTTP request pipeline pass
            Task.Run(async () => await SignInManager.SignOutAsync()).GetAwaiter().GetResult();
        }
    }
}
