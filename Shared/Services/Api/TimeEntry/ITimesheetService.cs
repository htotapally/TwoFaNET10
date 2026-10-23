using Shared.Models;

namespace Shared.Services.Api.TimeEntry
{
    public interface ITimesheetService
    {
        Task<List<TimeEntryDto>> GetUserRecordsAsync(string userId, DateTime start, DateTime end);
        Task<bool> UpdateDayStatusAsync(string userId, DateTime date, string newStatus);
    }
}
