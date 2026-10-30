using Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

using Shared.Models;
using Shared.Services.Api.TimeEntry;

namespace Shared.Services.Impl.TimeEntry
{

    public class TimesheetService : ITimesheetService
    {
        private readonly ImirsDbContext _dbContext;

        public TimesheetService(ImirsDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<TimeEntryDto>> GetUserRecordsAsync(string userId, DateTime start, DateTime end)
        {
            List<TimeEntryCompositeDto> rawEntries = await (
                from te in _dbContext.TimeEntries
                join cu in _dbContext.CdotUsers on te.UserId equals cu.Id
                join co in _dbContext.Companies on cu.CompanyId equals co.CompanyId
                where te.UserId == userId &&
                      te.EntryDate.Date >= start.Date &&
                      te.EntryDate.Date < end.Date
                orderby te.EntryDate
                select new TimeEntryCompositeDto
                {
                    TimeEntryEntity = te,
                    UserEntity = cu,
                    CompanyEntity = co
                }
            ).ToListAsync();


            return rawEntries.Select(e => new TimeEntryDto
            {
                TimeEntryId = e.TimeEntryId,
                UserId = e.UserId,
                ProjectId = e.ProjectId,
                Section = e.Section,
                Task = e.Task,
                HoursWorked = (decimal)e.HoursWorked,
                Comments = e.Comments,
                AdminComments = e.AdminComments,
                VehicleUse = e.VehicleUse,
                EntryDate = e.EntryDate,
                Status = e.Status
            }).ToList();
        }



        public async Task<bool> UpdateDayStatusAsync(string userId, DateTime date, string newStatus)
        {
            List<CdotOrData.Entities.TimeEntry> targetEntries = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                    .ToListAsync<CdotOrData.Entities.TimeEntry>(
                        _dbContext.TimeEntries
                            .Where(e => e.UserId == userId && e.EntryDate.Date == date.Date)
                    );

            if (!targetEntries.Any()) return false;

            foreach (var entry in targetEntries)
            {
                entry.Status = newStatus;
                // _dbContext.Entry(entry).State = EntityState.Modified;
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
