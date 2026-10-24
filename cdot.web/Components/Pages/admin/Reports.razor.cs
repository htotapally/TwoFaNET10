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

        // 🟢 ADDED: Structural parameter query bindings for workflow tracking values
        [Parameter][SupplyParameterFromQuery] public string? Section { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? Task { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? Subtask { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? UserId { get; set; }

        protected List<TimeEntryDto>? entries { get; set; }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                // 🌟 EXPANDED: Append the new parameters cleanly to your stateless API request pipeline string
                string requestUrl = $"/api/admin/reports?startDate={Uri.EscapeDataString(StartDate ?? "")}" +
                                    $"&endDate={Uri.EscapeDataString(EndDate ?? "")}" +
                                    $"&projectId={Uri.EscapeDataString(ProjectId ?? "")}" +
                                    $"&section={Uri.EscapeDataString(Section ?? "")}" +
                                    $"&task={Uri.EscapeDataString(Task ?? "")}" +
                                    $"&subtask={Uri.EscapeDataString(Subtask ?? "")}" +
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
