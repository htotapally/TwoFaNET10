using CdotOrData.Entities;

using Infrastructure.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

using Shared.Models;
using Shared.Services.Api;

using static fdotwebapp.Pages.Admin.TimesheetApproval;

namespace cdotweb.Components.Pages.admin
{
    public partial class Reports
    {
        [Inject] protected ImirsDbContext DbContext { get; set; } = null!;
        [Inject] protected HttpClient Http { get; set; } = null!;
        [Inject] private NavigationManager Nav { get; set; } = null!;
        [Inject] protected ICompanyService CompanyService { get; set; } = default!;

        [Parameter][SupplyParameterFromQuery] public DateTime? StartDate { get; set; }
        [Parameter][SupplyParameterFromQuery] public DateTime? EndDate { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? CompanyId { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? ProjectId { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? Section { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? Task { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? Subtask { get; set; }
        [Parameter][SupplyParameterFromQuery] public string? UserId { get; set; }

        [Parameter][SupplyParameterFromQuery(Name = "tab")] public string ActiveTab { get; set; } = "table";

        protected List<TimeEntryDto>? entries { get; set; }
        protected List<CompanyDto> CompaniesList { get; set; } = new();
        protected List<Project> ProjectsList { get; set; } = new();
        protected List<Sections> SectionsList { get; set; } = new();
        protected List<TaskItem> TasksList { get; set; } = new();
        protected int SelectedCompanyId { get; set; } = 0;
        protected List<EmployeeLookup> EmployeesList { get; set; } = new();
        protected bool IsLoading { get; set; } = false;


        protected async Task OnCompanyChanged(ChangeEventArgs e)
        {
            var incomingValue = e.Value?.ToString();
            EmployeesList.Clear();
            UserId = string.Empty;

            if (string.IsNullOrEmpty(incomingValue) || incomingValue == "0")
            {
                SelectedCompanyId = 0;
                CompanyId = string.Empty;
                StateHasChanged();
                return;
            }

            IsLoading = true;
            try
            {
                if (int.TryParse(incomingValue.Trim(), out int parsedCompanyId))
                {
                    SelectedCompanyId = parsedCompanyId;
                    CompanyId = parsedCompanyId.ToString();

                    var companyUsers = await CompanyService.GetUsersByCompanyIdAsync(parsedCompanyId);
                    if (companyUsers != null)
                    {
                        EmployeesList = companyUsers
                            .Select(u => new EmployeeLookup
                            {
                                UserId = u.Id,
                                FullName = $"{u.LastName}, {u.FirstName}"
                            })
                            .OrderBy(emp => emp.FullName)
                            .ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error retrieving company user list: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                StateHasChanged();
            }
        }

        protected void SetActiveTab(string tabName)
        {
            ActiveTab = tabName;
            StateHasChanged();
        }

        protected async Task RunReport()
        {
            IsLoading = true;
            try
            {
                string startStr = StartDate?.ToString("yyyy-MM-dd") ?? string.Empty;
                string endStr = EndDate?.ToString("yyyy-MM-dd") ?? string.Empty;

                string requestUrl = $"/api/admin/reports?startDate={Uri.EscapeDataString(startStr)}" +
                                    $"&endDate={Uri.EscapeDataString(endStr)}" +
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
            finally
            {
                IsLoading = false;
                StateHasChanged();
            }
        }

        protected string GetDownloadUrl()
        {
            string startStr = StartDate?.ToString("yyyy-MM-dd") ?? string.Empty;
            string endStr = EndDate?.ToString("yyyy-MM-dd") ?? string.Empty;

            return $"/api/admin/reports/export?startDate={Uri.EscapeDataString(startStr)}" +
                   $"&endDate={Uri.EscapeDataString(endStr)}" +
                   $"&companyId={Uri.EscapeDataString(CompanyId ?? "")}" +
                   $"&projectId={Uri.EscapeDataString(ProjectId ?? "")}" +
                   $"&section={Uri.EscapeDataString(Section ?? "")}" +
                   $"&task={Uri.EscapeDataString(Task ?? "")}" +
                   $"&subtask={Uri.EscapeDataString(Subtask ?? "")}" +
                   $"&userId={Uri.EscapeDataString(UserId ?? "")}";
        }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                CompaniesList = await CompanyService.GetAllCompaniesAsync();
                ProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();

                var rawSections = await DbContext.Sections.AsNoTracking().Where(s => s.Section != null && s.Section != "").Select(s => s.Section).Distinct().OrderBy(s => s).ToListAsync();
                SectionsList = rawSections.Select(s => new Sections { Section = s }).ToList();

                var rawTasks = await DbContext.TaskItems.AsNoTracking().Where(t => t.TaskName != null && t.TaskName != "").Select(t => t.TaskName).Distinct().OrderBy(t => t).ToListAsync();
                TasksList = rawTasks.Select(t => new TaskItem { TaskName = t }).ToList();

                // ==========================================
                // 🌟 ADD THIS BLOCK: Stateless Employee Lookup
                // ==========================================
                if (!string.IsNullOrEmpty(CompanyId) && int.TryParse(CompanyId, out int parsedCompanyId))
                {
                    SelectedCompanyId = parsedCompanyId;
                    var companyUsers = await CompanyService.GetUsersByCompanyIdAsync(parsedCompanyId);
                    if (companyUsers != null)
                    {
                        EmployeesList = companyUsers
                            .Select(u => new EmployeeLookup
                            {
                                UserId = u.Id,
                                FullName = $"{u.LastName}, {u.FirstName}"
                            })
                            .OrderBy(emp => emp.FullName)
                            .ToList();
                    }
                }
                else
                {
                    EmployeesList.Clear();
                    SelectedCompanyId = 0;
                }
                // ==========================================

                string startStr = StartDate?.ToString("yyyy-MM-dd") ?? "";
                string endStr = EndDate?.ToString("yyyy-MM-dd") ?? "";

                string requestUrl = $"/api/admin/reports?startDate={Uri.EscapeDataString(startStr)}" +
                                    $"&endDate={Uri.EscapeDataString(endStr)}" +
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
