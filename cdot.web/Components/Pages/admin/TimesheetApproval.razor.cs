using CdotOrData.Entities;

using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

using Radzen;
using Radzen.Blazor;

using Shared.Services.Api;

namespace fdotwebapp.Pages.Admin
{
    public partial class TimesheetApproval : ComponentBase
    {
        [Inject] protected HttpClient Http { get; set; } = default!;
        [Inject] protected NavigationManager NavManager { get; set; } = default!;
        [Inject] protected IHttpContextAccessor HttpContextAccessor { get; set; } = default!;
        [Inject] protected global::Infrastructure.Data.ImirsDbContext imirsDbContext { get; set; } = default!;
        [Inject] protected ICompanyService CompanyService { get; set; } = default!;

        protected string? SelectedUserId { get; set; }
        protected DateTime TargetWeekDate { get; set; } = DateTime.Today;
        protected bool IsLoading { get; set; } = false;

        protected RadzenDataGrid<DaySummaryViewModel>? grid;
        protected List<EmployeeLookup> EmployeesList { get; set; } = new();
        protected List<TimeEntry> ShiftRecords { get; set; } = new();
        protected List<Project> MasterProjectsList { get; set; } = new();
        protected List<DaySummaryViewModel> WeeklySummaryList { get; set; } = new();

        protected List<CompanyDto> CompaniesList { get; set; } = new();

        protected string? SelectedCompanyId { get; set; }

        protected override async Task OnInitializedAsync()
        {
            IsLoading = true;
            try
            {
                // CompaniesList = await imirsDbContext.Companies.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
                CompaniesList = await CompanyService.GetAllCompaniesAsync();

                MasterProjectsList = await imirsDbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();

                using var handler = new HttpClientHandler { UseCookies = true };
                using var client = new HttpClient(handler);
                client.BaseAddress = new Uri(NavManager.BaseUri);

                var cookieHeader = HttpContextAccessor.HttpContext?.Request.Headers["Cookie"].ToString();
                if (!string.IsNullOrEmpty(cookieHeader))
                {
                    client.DefaultRequestHeaders.Add("Cookie", cookieHeader);
                }

                var apiUsers = await client.GetFromJsonAsync<List<Shared.Models.UserDto>>("/api/account/users");
                if (apiUsers != null)
                {
                    EmployeesList = apiUsers
                        .Select(u => new EmployeeLookup
                        {
                            UserId = u.Id,
                            FullName = u.LastName + ", " + u.FirstName
                        })
                        .OrderBy(u => u.FullName)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"API Handshake Interruption Logged: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                StateHasChanged();
            }
        }

        protected async Task HandleUserSelection(string incomingValue)
        {
            var matchedEmployee = EmployeesList.FirstOrDefault(e => e.FullName == incomingValue || e.UserId == incomingValue);

            if (matchedEmployee != null)
            {
                SelectedUserId = matchedEmployee.UserId;
            }
            else
            {
                SelectedUserId = incomingValue;
            }

            await LoadTimesheetDataForSelectedUser();
        }

        protected async Task OnDateChanged(ChangeEventArgs e)
        {
            if (DateTime.TryParse(e.Value?.ToString(), out var parsedDate))
            {
                TargetWeekDate = parsedDate;
                await LoadTimesheetDataForSelectedUser();
            }
        }

        protected async Task LoadTimesheetDataForSelectedUser()
        {
            if (string.IsNullOrEmpty(SelectedUserId)) return;

            IsLoading = true;
            try
            {
                int diff = (7 + (TargetWeekDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                DateTime startWeekDate = TargetWeekDate.AddDays(-1 * diff).Date;
                DateTime endWeekDate = startWeekDate.AddDays(7).Date;

                string formattedDate = startWeekDate.ToString("yyyy-MM-dd");
                string apiRoute = $"/api/time-entries/weekly/{formattedDate}/{SelectedUserId}";

                var responseRecords = await Http.GetFromJsonAsync<List<CdotOrData.Entities.TimeEntry>>(apiRoute);
                var entriesList = responseRecords ?? new List<CdotOrData.Entities.TimeEntry>();

                WeeklySummaryList.Clear();
                for (int i = 0; i < 7; i++)
                {
                    var loopDate = startWeekDate.AddDays(i);

                    var dayEntries = entriesList
                        .Where(e => e.EntryDate.ToString("yyyy-MM-dd") == loopDate.ToString("yyyy-MM-dd"))
                        .ToList();

                    string status = "Draft";
                    if (dayEntries.Any(e => e.Status == "Rejected")) status = "Rejected";
                    else if (dayEntries.Any() && dayEntries.All(e => e.Status == "Approved")) status = "Approved";

                    WeeklySummaryList.Add(new DaySummaryViewModel
                    {
                        Date = loopDate,
                        Entries = dayEntries,
                        TotalHours = dayEntries.Sum(e => (decimal)e.HoursWorked),
                        WorkflowStatus = status
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dashboard Master Hour Sync Error: {ex.Message}");
                WeeklySummaryList.Clear();
            }
            finally
            {
                IsLoading = false;
                StateHasChanged();
            }
        }

        protected void OnRowRender(RowRenderEventArgs<DaySummaryViewModel> args)
        {
            if (args.Data.WorkflowStatus == "Approved")
            {
                args.Attributes.Add("style", "background-color: #f0fdf4; color: #14532d; border-left: 3px solid #16a34a;");
            }
            else if (args.Data.WorkflowStatus == "Rejected")
            {
                args.Attributes.Add("style", "background-color: #fef2f2; color: #7f1d1d; border-left: 3px solid #dc2626;");
            }
            else
            {
                args.Attributes.Add("style", "background-color: #f8fafc; color: #334155; border-left: 3px solid #94a3b8;");
            }
        }

        protected string GetStatusBadgeColor(string status) => status switch
        {
            "Approved" => "#16a34a",
            "Rejected" => "#dc2626",
            _ => "#64748b"
        };

        protected string GetProjectName(string projectId)
        {
            if (MasterProjectsList == null) return projectId;
            var proj = MasterProjectsList.FirstOrDefault(p => p.ProjectId.ToString() == projectId);
            return proj != null ? proj.ProjectName : $"Project ID: {projectId}";
        }

        protected async Task UpdateDayStatus(DateTime date, string newStatus)
        {
            IsLoading = true;
            try
            {
                // 1. Target the historical entries using the accurate date string range matching format
                string targetDateStr = date.ToString("yyyy-MM-dd");

                // 🚀 THE FIX: Identify and extract the records currently modified inside the grid panel
                var dayEntriesToUpdate = WeeklySummaryList
                    .FirstOrDefault(w => w.Date.ToString("yyyy-MM-dd") == targetDateStr)?
                    .Entries;

                if (dayEntriesToUpdate != null && dayEntriesToUpdate.Any())
                {
                    foreach (var inputEntry in dayEntriesToUpdate)
                    {
                        // Fetch the original entity tracking row out of the primary context manager
                        var dbEntry = await imirsDbContext.TimeEntries
                            .FirstOrDefaultAsync(e => e.TimeEntryId == inputEntry.TimeEntryId);

                        if (dbEntry != null)
                        {
                            dbEntry.Status = newStatus;
                            dbEntry.DateApproved = DateTime.Now;

                            // 🎯 PERSIST LIVE TEXT: Syncs the text changes typed into the input boxes directly to SQL
                            dbEntry.AdminComments = inputEntry.AdminComments;

                            // Optional: Track which admin manager processed this audit
                            // dbEntry.ApprovedBy = currentAdminUserKey;

                            imirsDbContext.Entry(dbEntry).State = EntityState.Modified;
                        }
                    }

                    await imirsDbContext.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to update administrative workflow tracking parameters: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                await LoadTimesheetDataForSelectedUser(); // Reload the grids to reflect the fresh data snapshot
            }
        }

        // Append this method directly inside your existing partial class file block:

        protected async Task UpdateWholeWeekStatus(string newStatus)
        {
            if (WeeklySummaryList == null || !WeeklySummaryList.Any()) return;

            IsLoading = true;
            try
            {
                // 🚀 BULK LOOP: Iterates through all 7 summary card models loaded into the memory grid
                foreach (var daySummary in WeeklySummaryList)
                {
                    if (daySummary.Entries != null && daySummary.Entries.Any())
                    {
                        foreach (var inputEntry in daySummary.Entries)
                        {
                            var dbEntry = await imirsDbContext.TimeEntries
                                .FirstOrDefaultAsync(e => e.TimeEntryId == inputEntry.TimeEntryId);

                            if (dbEntry != null)
                            {
                                dbEntry.Status = newStatus;
                                dbEntry.DateApproved = DateTime.Now;

                                // Captures live typed comment notes for all edited fields across the whole week matrix
                                dbEntry.AdminComments = inputEntry.AdminComments;

                                imirsDbContext.Entry(dbEntry).State = EntityState.Modified;
                            }
                        }
                    }
                }

                // Commit all changes across the 7-day layout in one single step
                await imirsDbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to execute bulk weekly operational updates: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                await LoadTimesheetDataForSelectedUser(); // Redraws layout matrices cleanly
            }
        }

        // 🎯 THE FIX: Syncs text inputs straight to the master ViewModel collection list
        protected void HandleChildEntryUpdate(CdotOrData.Entities.TimeEntry updatedEntry)
        {
            foreach (var daySummary in WeeklySummaryList)
            {
                var targetRecord = daySummary.Entries.FirstOrDefault(e => e.TimeEntryId == updatedEntry.TimeEntryId);
                if (targetRecord != null)
                {
                    // Sync the text comment change directly inside the parent data layer memory heap
                    targetRecord.AdminComments = updatedEntry.AdminComments;
                    break;
                }
            }
        }

        protected async Task OnCompanyChanged(ChangeEventArgs e)
        {
            // 1. Capture the selected dropdown value string
            SelectedCompanyId = e.Value?.ToString();

            // 2. Clear out structural UI states to prevent stale data mismatch lines
            SelectedUserId = string.Empty;
            WeeklySummaryList.Clear();
            EmployeesList.Clear(); // Empty out the worker dropdown list

            // 3. Exit early if the user selected "-- All Companies --" or an empty row
            if (string.IsNullOrEmpty(SelectedCompanyId))
            {
                StateHasChanged();
                return;
            }

            IsLoading = true;
            try
            {
                // 4. Safely parse the string value to an integer for the API call
                if (int.TryParse(SelectedCompanyId.Trim(), out int parsedCompanyId))
                {
                    // 🚀 Call your injected API service wrapper directly
                    var companyUsers = await CompanyService.GetUsersByCompanyIdAsync(parsedCompanyId);

                    if (companyUsers != null)
                    {
                        // 5. Map the incoming DTO models straight onto your existing employee dropdown container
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
                    System.Diagnostics.Debug.WriteLine($"Warning: SelectedCompanyId '{SelectedCompanyId}' could not be parsed to an integer.");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error retrieving company user matrix layers: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                StateHasChanged(); // Force the Blazor DOM layer to refresh immediately
            }
        }


        public class EmployeeLookup
        {
            public string? UserId { get; set; }
            public string? FullName { get; set; }
        }

        public class DaySummaryViewModel
        {
            public DateTime Date { get; set; }
            public List<TimeEntry> Entries { get; set; } = new();
            public decimal TotalHours { get; set; }
            public string WorkflowStatus { get; set; } = "Draft";
        }
    }
}
