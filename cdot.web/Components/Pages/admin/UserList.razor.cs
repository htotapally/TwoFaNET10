using Microsoft.AspNetCore.Components;

using Shared.Models;

namespace cdotweb.Components.Pages.admin
{
    public partial class UserList
    {
        // 🌟 THE CURE: Inject the system HttpClient to cleanly reuse your new API route!
        [Inject]
        protected HttpClient Http { get; set; } = default!;

        protected List<UserDto>? UsersList { get; set; }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                // 🚀 Zero duplicate DB queries: Pulls the dataset straight out of your newly minted API endpoint channel!
                UsersList = await Http.GetFromJsonAsync<List<UserDto>>("/api/account/users");
            }
            catch (System.Exception)
            {
                // Fallback safe initialization block prevents page element parsing crashes if network drops
                UsersList = new List<UserDto>();
            }
        }
    }
}
