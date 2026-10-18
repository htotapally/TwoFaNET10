using System.Security.Claims;

using cdotapp.Features.Lookups;
using cdotapp.Features.TimeEntries.Commands;
using cdotapp.Features.TimeEntries.Queries; // 🌟 Ensure Queries namespace is imported

using CdotOrData.Entities;

using MediatR;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace fdotwebapp.Pages.Timesheet
{
    public class DailyBase : ComponentBase
    {
        // 🌟 DI CLEANUP: Use MediatR directly on the server to optimize database operations!
        [Inject] protected ISender Mediator { get; set; } = default!;
        [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
        [Inject] private NavigationManager Nav { get; set; } = default!;

        // Captures dates from the GET request URL bar queries string (?targetDate=yyyy-MM-dd)
        [Parameter][SupplyParameterFromQuery] public string? TargetDate { get; set; }

        // 🌟 FORM BINDING LAYER: Collects all row parameters automatically from the POST context
        [SupplyParameterFromForm] protected List<TimeEntry>? DailyEntries { get; set; }

        // Cascading request pipeline container to read specialized action button values
        [CascadingParameter] private Microsoft.AspNetCore.Http.HttpContext? HttpContext { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;

        protected FilterLookupContainerDto Lookups { get; set; } = new(
            Companies: new(), Projects: new(), Sections: new(), Tasks: new(), Users: new()
        );

        protected override async Task OnParametersSetAsync()
        {
            // 1. Resolve selected shift date out of query strings
            if (!string.IsNullOrWhiteSpace(TargetDate) && DateTime.TryParse(TargetDate, out var parsedDate))
            {
                SelectedDate = parsedDate;
            }

            // 2. Fetch dropdown filter criteria cleanly in memory via MediatR
            Lookups = await Mediator.Send(new GetFilterLookupsQuery());

            // 3. If DailyEntries is null, it's an initial GET load, so pull history from SQL Server
            if (DailyEntries == null)
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                DailyEntries = await Mediator.Send(new GetDailyTimeEntriesQuery(SelectedDate, currentUserId));

                if (DailyEntries == null || !DailyEntries.Any())
                {
                    DailyEntries = new List<TimeEntry>();
                    AddNewRow();
                }
            }
        }

        protected async Task HandleFormSubmitAsync()
        {
            DailyEntries ??= new List<TimeEntry>();

            if (HttpContext == null) return;

            // Read which action button directed the POST transmission string
            var formCollection = await HttpContext.Request.ReadFormAsync();
            string actionValue = formCollection["action"]!;

            if (actionValue == "add-row")
            {
                AddNewRow();
                return;
            }

            if (actionValue.StartsWith("remove:"))
            {
                int indexToRemove = int.Parse(actionValue.Split(':')[1]);
                if (indexToRemove >= 0 && indexToRemove < DailyEntries.Count)
                {
                    DailyEntries.RemoveAt(indexToRemove);
                }
                return;
            }

            if (actionValue == "save")
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                foreach (var entry in DailyEntries)
                {
                    entry.EntryDate = SelectedDate;
                    entry.UserId = currentUserId;
                }

                var commandRequest = new SaveDailyTimeEntriesCommand(SelectedDate, DailyEntries, currentUserId);
                bool isSaved = await Mediator.Send(commandRequest);

                if (isSaved)
                {
                    // Clean Post-Redirect-Get pattern drops duplicate form post tokens
                    Nav.NavigateTo($"/timesheet/daily?targetDate={SelectedDate:yyyy-MM-dd}", forceLoad: true);
                }
            }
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
                ProjectId = string.Empty,
                Comments = "",
                AdminComments = ""
            });
        }

        protected decimal CalculateGrandTotal()
        {
            return DailyEntries?.Sum(r => (decimal)r.HoursWorked) ?? 0.00m;
        }
    }
}
