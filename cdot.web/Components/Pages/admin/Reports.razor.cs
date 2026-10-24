using CdotOrData.Entities;

using Infrastructure.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotweb.Components.Pages.admin
{
    public partial class Reports
    {
        [Inject] protected ImirsDbContext DbContext { get; set; } = null!;

        [Inject] protected HttpClient Http { get; set; } = null!;

        [Inject] private NavigationManager Nav { get; set; } = null!;

        [Parameter][SupplyParameterFromQuery] public string? StartDate { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? EndDate { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? CompanyId { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? ProjectId { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? Section { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? Task { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? Subtask { get; set; }

        [Parameter][SupplyParameterFromQuery] public string? UserId { get; set; }

        protected List<TimeEntryDto>? entries { get; set; }

        protected List<CdotOrData.Entities.Company> CompaniesList { get; set; } = new();

        protected List<Project> ProjectsList { get; set; } = new();

        protected List<Sections> SectionsList { get; set; } = new();

        protected List<TaskItem> TasksList { get; set; } = new();

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                // 🚀 POPULATE SELECTORS: Parallel context query tracks raw company rows
                CompaniesList = await DbContext.Companies.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
                ProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();

                var rawSections = await DbContext.Sections.AsNoTracking().Where(s => s.Section != null && s.Section != "").Select(s => s.Section).Distinct().OrderBy(s => s).ToListAsync();
                SectionsList = rawSections.Select(s => new Sections { Section = s }).ToList();

                var rawTasks = await DbContext.TaskItems.AsNoTracking().Where(t => t.TaskName != null && t.TaskName != "").Select(t => t.TaskName).Distinct().OrderBy(t => t).ToListAsync();
                TasksList = rawTasks.Select(t => new TaskItem { TaskName = t }).ToList();

                // 🚀 API UPDATE: Append companyId down into your stateless endpoint web query string
                string requestUrl = $"/api/admin/reports?startDate={Uri.EscapeDataString(StartDate ?? "")}" +
                                    $"&endDate={Uri.EscapeDataString(EndDate ?? "")}" +
                                    $"&companyId={Uri.EscapeDataString(CompanyId ?? "")}" +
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
