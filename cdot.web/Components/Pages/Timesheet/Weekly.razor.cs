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
        // 🎯 THE FIX: Inject the HTTP client instance directly into the component scope
        [Inject] protected HttpClient Http { get; set; } = default!;

        [Inject] protected ImirsDbContext DbContext { get; set; } = default!;
        [Inject] protected AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

        [Parameter][SupplyParameterFromQuery] public string? TargetWeekDate { get; set; }

        protected DateTime SelectedDate { get; set; } = DateTime.Today;
        protected List<DateTime> WeeklyDaysList { get; set; } = new();
        protected List<Project> MasterProjectsList { get; set; } = new();
        protected Dictionary<DateTime, decimal> DailyHoursMap { get; set; } = new();

        protected override async Task OnParametersSetAsync()
        {
            if (!string.IsNullOrWhiteSpace(TargetWeekDate) && DateTime.TryParse(TargetWeekDate, out var parsedDate))
            {
                SelectedDate = parsedDate;
            }

            MasterProjectsList = await DbContext.Projects.AsNoTracking().OrderBy(p => p.ProjectName).ToListAsync();

            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            string currentUserId = authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";

            int diff = (7 + (SelectedDate.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime startOfWeek = SelectedDate.AddDays(-1 * diff).Date;

            WeeklyDaysList.Clear();
            for (int i = 0; i < 7; i++)
            {
                WeeklyDaysList.Add(startOfWeek.AddDays(i));
            }

            try
            {
                string formattedDate = SelectedDate.ToString("yyyy-MM-dd");
                string apiRoute = $"/api/time-entries/weekly/{formattedDate}/{currentUserId}";

                // 🚀 Now compiled accurately as an active property instance call!
                var responseEntries = await Http.GetFromJsonAsync<List<TimeEntry>>(apiRoute);
                var entriesList = responseEntries ?? new List<TimeEntry>();

                DailyHoursMap = entriesList
                    .GroupBy(e => e.EntryDate.Date)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(e => (decimal)e.HoursWorked)
                    );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Weekly Time Entry Web Service Error: {ex.Message}");
                DailyHoursMap = new Dictionary<DateTime, decimal>();
            }
        }
    }
}
