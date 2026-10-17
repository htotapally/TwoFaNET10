using System.Security.Claims;

using cdotapp.Features.Lookups;
using cdotapp.Features.TimeEntries.Commands;

using CdotOrData.Entities;

using MediatR;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace cdotweb.Pages.Timesheet
{
    public class DailyBase : ComponentBase
    {
        [Inject] protected ISender Mediator { get; set; } = default!;

        [Inject]
        private AuthenticationStateProvider AuthStateProvider { get; set; }

        [Inject]
        private HttpClient Http { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;

        // 🔄 UPDATED: Binds your layout loop directly onto your live table class type
        protected List<TimeEntry> DailyEntries { get; set; } = new();

        protected FilterLookupContainerDto Lookups { get; set; } = new(
            Companies: new(), Projects: new(), Sections: new(), Tasks: new(), Users: new()
        );

        protected override async Task OnInitializedAsync()
        {
            Lookups = await Mediator.Send(new GetFilterLookupsQuery());
            DailyEntries = new List<TimeEntry>();
            AddNewRow();
        }

        protected void AddNewRow()
        {
            DailyEntries.Add(new TimeEntry
            {
                EntryDate = SelectedDate,
                DateSubmitted = DateTime.Now,
                Status = "Draft",
                HoursWorked = 0,
                VehicleUse = "0",
                ProjectId = null,
                Section = null,
                Task = null,
                Comments = "",
                AdminComments = ""
            });

            StateHasChanged();
        }

        protected void RemoveRow(TimeEntry targetRow)
        {
            if (DailyEntries.Contains(targetRow))
            {
                DailyEntries.Remove(targetRow);
                StateHasChanged();
            }
        }

        protected decimal CalculateGrandTotal()
        {
            return DailyEntries.Sum(r => r.HoursWorked);
        }

        /*
        protected async Task SaveDailyTimeAsync()
        {
            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            string currentUserId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var commandRequest = new SaveDailyTimeEntriesCommand(SelectedDate, DailyEntries, currentUserId);
            bool isSaved = await Mediator.Send(commandRequest);

            if (isSaved)
            {
                System.Diagnostics.Debug.WriteLine("=== DATA SUCCESSFULLY WRITTEN TO TIMEENTRIES TABLE ===");
            }
        }
        */

        protected async Task SaveDailyTimeAsync()
        {
            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            var commandRequest = new SaveDailyTimeEntriesCommand(SelectedDate, DailyEntries, currentUserId);

            // Hit the direct minimal endpoint over HTTP
            var response = await Http.PostAsJsonAsync("/api/time-entries", commandRequest);

            if (response.IsSuccessStatusCode)
            {
                bool isSaved = await response.Content.ReadFromJsonAsync<bool>();
                if (isSaved)
                {
                    System.Diagnostics.Debug.WriteLine("=== DATA SUCCESSFULLY WRITTEN TO TIMEENTRIES VIA DIRECT ENDPOINT ===");
                }
            }
        }
    }
}
