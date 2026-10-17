using CdotOrData.Entities;

using Infrastructure.Data;

using MediatR;

namespace cdotapp.Features.TimeEntries.Queries
{
    public record GetDailyTimeEntriesQuery(DateTime Date, string UserId) : IRequest<List<TimeEntry>>;

    public class GetDailyTimeEntriesQueryHandler(ImirsDbContext db) : IRequestHandler<GetDailyTimeEntriesQuery, List<TimeEntry>>
    {
        public async Task<List<TimeEntry>> Handle(GetDailyTimeEntriesQuery request, CancellationToken cancellationToken)
        {
            var targetDate = request.Date.Date;

            var query = db.TimeEntries
                .Where(t => t.EntryDate == targetDate && t.UserId == request.UserId)
                .OrderBy(t => t.TimeEntryId);


            return await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .ToListAsync(query, cancellationToken);
        }
    }
}
