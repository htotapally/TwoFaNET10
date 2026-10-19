using Microsoft.AspNetCore.Components;

using Shared.Models;

namespace cdotweb.Components.Pages.admin
{
    public partial class Reports
    {
        [Inject]
        protected HttpClient Http { get; set; } = null!;

        [Inject]
        private NavigationManager Nav { get; set; } = null!;

        [Parameter][SupplyParameterFromQuery] public string? StartDate { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? EndDate { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? ProjectId { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? UserId { get; set; }

        protected List<TimeEntryDto>? entries { get; set; }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                // 🌟 FIXED: Convert the request to an explicit HTTP GET using query parameters strings!
                // This matches the stateless API routing format perfectly and handles initial null values cleanly.
                string requestUrl = $"/api/admin/reports?startDate={Uri.EscapeDataString(StartDate ?? "")}" +
                                    $"&endDate={Uri.EscapeDataString(EndDate ?? "")}" +
                                    $"&projectId={Uri.EscapeDataString(ProjectId ?? "")}" +
                                    $"&userId={Uri.EscapeDataString(UserId ?? "")}";

                entries = await Http.GetFromJsonAsync<List<TimeEntryDto>>(requestUrl);
            }
            catch (Exception)
            {
                entries = new List<TimeEntryDto>();
            }
        }
    }
}
