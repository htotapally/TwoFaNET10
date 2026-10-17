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
        [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
        [Inject] private HttpClient Http { get; set; } = default!;

        private DateTime _selectedDate = DateTime.Today;

        // 🌟 THE FIX: Intercept change tracking loops smoothly inside a backing property block definition!
        protected DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                if (_selectedDate != value)
                {
                    _selectedDate = value;
                    // Fire and forget asynchronous loading task safely to unblock UI thread execution
                    InvokeAsync(async () => await LoadTimeEntriesForSelectedDateAsync());
                }
            }
        }

        protected List<TimeEntry> DailyEntries { get; set; } = new();

        protected FilterLookupContainerDto Lookups { get; set; } = new(
            Companies: new(), Projects: new(), Sections: new(), Tasks: new(), Users: new()
        );

        protected override async Task OnInitializedAsync()
        {
            Lookups = await Mediator.Send(new GetFilterLookupsQuery());
            await LoadTimeEntriesForSelectedDateAsync(); // 🌟 Load on startup
        }

        // 🌟 THE CORE FETCH LAYER: Resolves backend records or falls back to an empty tracking placeholder row
        protected async Task LoadTimeEntriesForSelectedDateAsync()
        {
            DailyEntries = null; // Forces your razor UI table to display the loading spinner immediately
            StateHasChanged();

            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            try
            {
                string formattedDate = _selectedDate.ToString("yyyy-MM-dd");
                var history = await Http.GetFromJsonAsync<List<TimeEntry>>($"/api/time-entries/{formattedDate}/{currentUserId}");

                if (history != null && history.Any())
                {
                    DailyEntries = history;
                }
                else
                {
                    DailyEntries = new List<TimeEntry>();
                    AddNewRow(); // Add empty row if database has no records for this date
                }
            }
            catch (Exception)
            {
                DailyEntries = new List<TimeEntry>();
                AddNewRow();
            }

            StateHasChanged();
        }

        protected void AddNewRow()
        {
            DailyEntries ??= new List<TimeEntry>();
            DailyEntries.Add(new TimeEntry
            {
                EntryDate = SelectedDate,
                DateSubmitted = DateTime.Now,
                Status = "Draft",
                HoursWorked = 0,
                VehicleUse = "0",
                ProjectId = string.Empty, // Match Required model configurations safely
                Section = null,
                Task = null,
                Comments = "",
                AdminComments = ""
            });

            StateHasChanged();
        }

        protected void RemoveRow(TimeEntry targetRow)
        {
            if (DailyEntries != null && DailyEntries.Contains(targetRow))
            {
                DailyEntries.Remove(targetRow);
                StateHasChanged();
            }
        }

        protected decimal CalculateGrandTotal()
        {
            // Force LINQ to evaluate and sum the rows strictly as a decimal sequence layout pass
            return DailyEntries?.Sum(r => (decimal)r.HoursWorked) ?? 0.00m;
        }


        protected async Task SaveDailyTimeAsync()
        {
            if (DailyEntries == null || !DailyEntries.Any()) return;

            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            // Enforce date synchronization down onto row properties before flushing values to table indices
            foreach (var entry in DailyEntries)
            {
                entry.EntryDate = SelectedDate;
                entry.UserId = currentUserId;
            }

            var commandRequest = new SaveDailyTimeEntriesCommand(SelectedDate, DailyEntries, currentUserId);
            var response = await Http.PostAsJsonAsync("/api/time-entries", commandRequest);

            if (response.IsSuccessStatusCode)
            {
                bool isSaved = await response.Content.ReadFromJsonAsync<bool>();
                if (isSaved)
                {
                    System.Diagnostics.Debug.WriteLine("=== DATA SUCCESSFULLY WRITTEN TO TIMEENTRIES VIA DIRECT ENDPOINT ===");
                    // Refresh data after save completes to fetch database-generated tracking IDs
                    await LoadTimeEntriesForSelectedDateAsync();
                }
            }
        }
    }
}
