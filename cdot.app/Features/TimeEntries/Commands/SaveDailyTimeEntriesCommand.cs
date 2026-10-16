using CdotOrData.Entities;

using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace cdotapp.Features.TimeEntries.Commands
{
    // 🧠 Transmits your native TimeEntries records directly to the pipeline
    public record SaveDailyTimeEntriesCommand(
        DateTime EntryDate,
        List<TimeEntry> Entries,
        string UserId
    ) : IRequest<bool>;

    public class SaveDailyTimeEntriesCommandHandler : IRequestHandler<SaveDailyTimeEntriesCommand, bool>
    {
        private readonly ImirsDbContext _context;

        public SaveDailyTimeEntriesCommandHandler(ImirsDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(SaveDailyTimeEntriesCommand request, CancellationToken cancellationToken)
        {
            if (request.Entries == null)
                return false;

            // 1. Fetch and wipe older entries for this User/Date combination to clean up edits cleanly
            var oldRecords = await _context.TimeEntries
                .Where(x => x.UserId == request.UserId && x.EntryDate.Date == request.EntryDate.Date)
                .ToListAsync(cancellationToken);

            if (oldRecords.Any())
            {
                _context.TimeEntries.RemoveRange(oldRecords);
            }

            // 2. Append the fresh matrix records if any exist
            if (request.Entries.Any())
            {
                foreach (var record in request.Entries)
                {
                    record.EntryDate = request.EntryDate.Date;
                    record.UserId = request.UserId;
                    record.DateSubmitted = DateTime.Now;
                    record.Status = "Draft"; // Maintained as an editable draft state

                    await _context.TimeEntries.AddAsync(record, cancellationToken);
                }
            }

            // 3. Commit changes to your central SQL Server tables
            var results = await _context.SaveChangesAsync(cancellationToken);
            return results >= 0;
        }
    }
}
