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

        protected List<TimeEntry>? DayEntries { get; set; }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                // 🚀 Hits your newly deployed Minimal API Endpoint safely over HTTP
                string formattedDate = TargetDate.ToString("yyyy-MM-dd");
                string apiRoute = $"/api/time-entries/{formattedDate}/{currentUserId}";

                var responseRecords = await Http.GetFromJsonAsync<List<TimeEntry>>(apiRoute);
                DayEntries = responseRecords ?? new List<TimeEntry>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Daily View Web Service Sync Interrupted: {ex.Message}");
                DayEntries = new List<TimeEntry>();
            }
        }

        protected string GetProjectName(string projectId)
        {
            if (ProjectsList == null) return projectId;
            var proj = ProjectsList.FirstOrDefault(p => p.ProjectId.ToString() == projectId);
            return proj != null ? proj.ProjectName : $"Project ID: {projectId}";
        }
    }
}
