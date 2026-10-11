using MediatR;

using Microsoft.AspNetCore.Components;

using Shared.Models;

using TwoFaNET10.Features.Accounts.Queries;

namespace cdotweb.Components.Pages.admin
{
    public partial class UserList : ComponentBase
    {
        [Inject]
        protected IMediator Mediator { get; set; } = default!;

        // ⬇️ FIXED: Expose a single public/protected property that matches your Razor file exactly
        protected List<UserDto>? Users { get; set; }

        protected override async Task OnInitializedAsync()
        {
            // Pulls the dataset straight from your query and populates the variable
            Users = await Mediator.Send(new GetUsersQuery());
        }
    }
}
