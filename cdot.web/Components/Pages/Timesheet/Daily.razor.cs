using System.Security.Claims;

using CdotOrData.Entities;

using Infrastructure.Data; // 🚀 Accesses your operational ImirsDbContext / ApplicationDbContext tables

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

using Shared.Services.Api; // 🚀 Connects to your modern, decoupled IUserService contract

namespace fdotwebapp.Pages.Timesheet
{
    public class DailyBase : ComponentBase
    {
        [Inject] protected ImirsDbContext DbContext { get; set; } = default!;

        [Inject] protected IUserService UserService { get; set; } = default!;

        [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

        [Inject] private NavigationManager Nav { get; set; } = default!;

        [Parameter][SupplyParameterFromQuery] public string? TargetDate { get; set; }

        [SupplyParameterFromForm] protected List<TimeEntry>? DailyEntries { get; set; }

        [CascadingParameter] private Microsoft.AspNetCore.Http.HttpContext? HttpContext { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;

        // Custom local container structures to populate dropdown filters statelessly
        protected List<Company> CompaniesList { get; set; } = new();

        protected List<Project> ProjectsList { get; set; } = new();

        protected List<Sections> SectionsList { get; set; } = new(); // Maps to your section database entity

        protected List<TaskItem> TasksList { get; set; } = new();

        protected override async Task OnParametersSetAsync()
        {
            if (!string.IsNullOrWhiteSpace(TargetDate) && DateTime.TryParse(TargetDate, out var parsedDate))
            {
                SelectedDate = parsedDate;
            }

            // 🚀 1. DIRECT LOOKUP EXTRACTION: Queries SQL tables directly in memory on request frames without MediatR!
            CompaniesList = await DbContext.Companies.AsNoTracking().OrderBy(c => c.CompanyName).ToListAsync();
            ProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();
            SectionsList = await DbContext.Sections.AsNoTracking().OrderBy(s => s.Section).ToListAsync();
            TasksList = await DbContext.TaskItems.AsNoTracking().OrderBy(t => t.TaskName).ToListAsync();

            if (DailyEntries == null)
            {
                var authState = await AuthStateProvider.GetAuthenticationStateAsync();
                string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

                // 🚀 2. DIRECT DATA QUERY: Fetches active daily timesheet rows directly via your EF Core Context
                DailyEntries = await DbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == SelectedDate.Date && e.UserId == currentUserId)
                    .OrderBy(e => e.TimeEntryId)
                    .ToListAsync();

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

                // 🚀 3. DIRECT PERSISTENCE ENGINE: Handles scrub-and-save database updates natively on the server!
                var existingRecords = await DbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == SelectedDate.Date && e.UserId == currentUserId)
                    .ToListAsync();

                if (existingRecords.Any())
                {
                    DbContext.TimeEntries.RemoveRange(existingRecords);
                }

                foreach (var entry in DailyEntries)
                {
                    entry.TimeEntryId = 0; // Reset auto-increment key indicators
                    entry.EntryDate = SelectedDate;
                    entry.UserId = currentUserId;
                    entry.DateSubmitted = DateTime.Now;
                    entry.Status = "Submitted";

                    await DbContext.TimeEntries.AddAsync(entry);
                }

                await DbContext.SaveChangesAsync();

                // Clean Post-Redirect-Get pattern drops duplicate form post tokens seamlessly
                Nav.NavigateTo($"/timesheet/daily?targetDate={SelectedDate:yyyy-MM-dd}", forceLoad: true);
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
