using System.Security.Claims;

using CdotOrData.Entities;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace fdotwebapp.Pages.Timesheet
{
    public partial class RepeatingDaysDetailsList : ComponentBase
    {
        [Inject] protected HttpClient Http { get; set; } = default!;
        [Inject] protected AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

        [Parameter] public DateTime TargetDate { get; set; }
        [Parameter] public List<Project>? ProjectsList { get; set; }
        [Parameter] public EventCallback<CdotOrData.Entities.TimeEntry> OnEntryUpdated { get; set; }

        protected List<TimeEntry>? DayEntries { get; set; }

        // 🎯 THE FIX: Tracking parameter state handles to block redundant layout wipes
        private DateTime _lastProcessedDate;
        private bool _isLoaded = false;

        protected override async Task OnParametersSetAsync()
        {
            // 🚀 ONLY FETCH IF THE DATE ACTUALLY CHANGES: Bypasses focus refresh redraw loops
            if (!_isLoaded || TargetDate != _lastProcessedDate)
            {
                _lastProcessedDate = TargetDate;
                await LoadDailyEntriesAsync();
            }
        }

        private async Task LoadDailyEntriesAsync()
        {
            try
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                string formattedDate = TargetDate.ToString("yyyy-MM-dd");
                string apiRoute = $"/api/time-entries/{formattedDate}/{currentUserId}";

                var responseRecords = await Http.GetFromJsonAsync<List<TimeEntry>>(apiRoute);
                DayEntries = responseRecords ?? new List<TimeEntry>();
                _isLoaded = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Daily View Web Service Sync Interrupted: {ex.Message}");
                DayEntries = new List<TimeEntry>();
            }
        }

        protected async Task OnCommentsChanged(CdotOrData.Entities.TimeEntry entry, string? newValue)
        {
            entry.AdminComments = newValue;

            if (OnEntryUpdated.HasDelegate)
            {
                await OnEntryUpdated.InvokeAsync(entry);
            }
        }

        protected string GetProjectName(string projectId)
        {
            if (ProjectsList == null) return projectId;
            var proj = ProjectsList.FirstOrDefault(p => p.ProjectId.ToString() == projectId);
            return proj != null ? proj.ProjectName : $"Project ID: {projectId}";
        }

        // Ensure this helper helper remains available inside RepeatingDaysDetailsList.razor.cs
        protected string GetStatusColor(string? status) => status switch
        {
            "Approved" => "#16a34a",
            "Rejected" => "#dc2626",
            "Submitted" => "#2563eb",
            _ => "#64748b"
        };

    }
}
