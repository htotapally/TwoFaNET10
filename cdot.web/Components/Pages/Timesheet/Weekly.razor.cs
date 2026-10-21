using System.Security.Claims;

using CdotOrData.Entities;

using Infrastructure.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace fdotwebapp.Pages.Timesheet
{
    public class WeeklyBase : ComponentBase
    {
        [Inject] protected ImirsDbContext DbContext { get; set; } = default!;
        [Inject] protected AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

        [Parameter][SupplyParameterFromQuery] public string? TargetWeekDate { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;
        protected List<DateTime> WeeklyDaysList { get; set; } = new();
        protected List<Project> MasterProjectsList { get; set; } = new();

        // 🟢 ADDED: Tracking structure maps calculated daily hour numbers to date markers directly
        protected Dictionary<DateTime, decimal> DailyHoursMap { get; set; } = new();

        protected override async Task OnParametersSetAsync()
        {
            if (!string.IsNullOrWhiteSpace(TargetWeekDate) && DateTime.TryParse(TargetWeekDate, out var parsedDate))
            {
                SelectedDate = parsedDate;
            }

            MasterProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();

            int diff = (7 + (SelectedDate.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime startOfWeek = SelectedDate.AddDays(-1 * diff).Date;
            DateTime endOfWeek = startOfWeek.AddDays(7).Date;

            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            // 🟢 ADDED: Extract aggregated summary totals directly from database records to ensure speed
            var hoursGroup = await DbContext.TimeEntries
                .Where(e => e.EntryDate.Date >= startOfWeek && e.EntryDate.Date < endOfWeek && e.UserId == currentUserId)
                .GroupBy(e => e.EntryDate.Date)
                .Select(g => new { g.Key, Total = g.Sum(e => (decimal)e.HoursWorked) })
                .ToListAsync();

            DailyHoursMap = hoursGroup.ToDictionary(x => x.Key, x => x.Total);

            WeeklyDaysList.Clear();
            for (int i = 0; i < 7; i++)
            {
                WeeklyDaysList.Add(startOfWeek.AddDays(i));
            }
        }
    }
}
