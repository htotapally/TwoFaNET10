using System.Security.Claims;

using CdotOrData.Entities;

using Infrastructure.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

using Shared.Services.Api;

namespace fdotwebapp.Pages.Timesheet
{
    public class DailyBase : ComponentBase
    {
        [Inject] protected ImirsDbContext DbContext { get; set; } = default!;
        [Inject] protected IUserService UserService { get; set; } = default!;
        [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
        [Inject] private NavigationManager Nav { get; set; } = default!;

        [Parameter][SupplyParameterFromQuery] public string? TargetDate { get; set; }

        // 🟢 FIXED: Removed the broken SupplyParameterFromForm attribute entirely
        protected List<TimeEntry>? DailyEntries { get; set; }

        [Parameter][SupplyParameterFromQuery] public int? ExtraRows { get; set; }

        [CascadingParameter] private Microsoft.AspNetCore.Http.HttpContext? HttpContext { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;
        protected List<Company> CompaniesList { get; set; } = new();
        protected List<Project> ProjectsList { get; set; } = new();
        protected List<Sections> SectionsList { get; set; } = new();
        protected List<TaskItem> TasksList { get; set; } = new();

        protected override async Task OnParametersSetAsync()
        {
            if (!string.IsNullOrWhiteSpace(TargetDate) && DateTime.TryParse(TargetDate, out var parsedDate))
            {
                SelectedDate = parsedDate;
            }

            CompaniesList = await DbContext.Companies.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
            ProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();
            SectionsList = await DbContext.Sections.AsNoTracking().OrderBy(s => s.Section).ToListAsync();
            TasksList = await DbContext.TaskItems.AsNoTracking().OrderBy(t => t.TaskName).ToListAsync();

            if (DailyEntries == null)
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                DailyEntries = await DbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == SelectedDate.Date && e.UserId == currentUserId)
                    .OrderBy(e => e.TimeEntryId)
                    .ToListAsync();

                if (DailyEntries == null)
                {
                    DailyEntries = new List<TimeEntry>();
                }

                // 🟢 2. ADD THIS RENDERING LOOP: Dynamically pushes additional layout lines to the UI screen context
                int linesToAdd = ExtraRows ?? 0;

                // Default baseline view handler behavior: ensure at least one active entry exists on a blank day sheet
                if (!DailyEntries.Any() && linesToAdd == 0)
                {
                    linesToAdd = 1;
                }

                for (int i = 0; i < linesToAdd; i++)
                {
                    DailyEntries.Add(new TimeEntry
                    {
                        EntryDate = SelectedDate,
                        UserId = currentUserId,
                        Status = "Draft",
                        HoursWorked = 0,
                        VehicleUse = "0",
                        ProjectId = string.Empty,
                        Comments = ""
                    });
                }
            }
        }

        protected async Task HandleFormSubmitAsync()
        {
            if (HttpContext == null) return;

            var formCollection = await HttpContext.Request.ReadFormAsync();
            string actionValue = formCollection["submitAction"]!;

            // Extract data fields flatly out of array sequences safely
            var rowIndices = formCollection["RowIndex"];
            var projectIds = formCollection["ProjectId"];
            var sections = formCollection["Section"];
            var tasks = formCollection["Task"];
            var hoursWorkedValues = formCollection["HoursWorked"];
            var commentsValues = formCollection["Comments"];
            var vehicleUses = formCollection["VehicleUse"];
            var timeEntryIds = formCollection["TimeEntryId"];

            var parsedEntries = new List<TimeEntry>();
            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            // Reconstruct object graph loop explicitly out of the POST request data parameters
            for (int i = 0; i < rowIndices.Count; i++)
            {
                decimal.TryParse(hoursWorkedValues[i], out var hours);

                parsedEntries.Add(new TimeEntry
                {
                    // 🟢 FIXED: Restored your exact model fields safely without referencing a company field
                    TimeEntryId = int.TryParse(timeEntryIds[i], out var eId) ? eId : 0,
                    UserId = currentUserId,
                    EntryDate = SelectedDate,
                    ProjectId = projectIds[i] ?? string.Empty,
                    Section = sections[i],
                    Task = tasks[i],
                    HoursWorked = hours,
                    Comments = commentsValues[i],
                    VehicleUse = vehicleUses[i],
                    Status = "Draft",
                    DateTimeEntered = DateTime.Now
                });
            }

            DailyEntries = parsedEntries;

            if (actionValue == "add-row")
            {
                AddNewRow();
                Nav.NavigateTo($"/timesheet/daily?targetDate={SelectedDate:yyyy-MM-dd}", forceLoad: true);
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
                var existingRecords = await DbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == SelectedDate.Date && e.UserId == currentUserId)
                    .ToListAsync();

                if (existingRecords.Any())
                {
                    DbContext.TimeEntries.RemoveRange(existingRecords);
                }

                foreach (var entry in DailyEntries)
                {
                    entry.TimeEntryId = 0; // Reset auto-increment keys indicator
                    entry.EntryDate = SelectedDate;
                    entry.UserId = currentUserId;
                    entry.DateSubmitted = DateTime.Now;
                    entry.Status = "Submitted";

                    await DbContext.TimeEntries.AddAsync(entry);
                }

                await DbContext.SaveChangesAsync();
                Nav.NavigateTo($"/timesheet/daily?targetDate={SelectedDate:yyyy-MM-dd}", forceLoad: true);
            }
        }

        protected void AddNewRow()
        {
            DailyEntries ??= new List<TimeEntry>();
            DailyEntries.Add(new TimeEntry
            {
                EntryDate = SelectedDate,
                DateTimeEntered = DateTime.Now,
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
