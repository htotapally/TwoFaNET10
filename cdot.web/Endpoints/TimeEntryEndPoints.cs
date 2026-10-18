using CdotOrData.Entities;

using Infrastructure.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace cdotweb.Endpoints
{
    public static class TimeEntryEndpoints
    {
        public static void MapTimeEntryEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/time-entries");

            // 🌟 1. STATEMENET POST HANDLER: Commits multiple daily timesheet rows directly down to SQL Server!
            group.MapPost("/", async (
                [FromBody] List<TimeEntry> entries,
                [FromServices] ImirsDbContext dbContext) =>
            {
                if (entries == null || !entries.Any()) return Results.Ok(false);

                try
                {
                    // Extract core routing filtering parameters from the initial row allocation pass
                    var targetDate = entries.First().EntryDate;
                    var targetUserId = entries.First().UserId;

                    // 1. Fetch and scrub out any pre-existing historical database rows for this user/date combination
                    var existingRecords = await dbContext.TimeEntries
                        .Where(e => e.EntryDate.Date == targetDate.Date && e.UserId == targetUserId)
                        .ToListAsync();

                    if (existingRecords.Any())
                    {
                        dbContext.TimeEntries.RemoveRange(existingRecords);
                    }

                    // 2. Insert the fresh, newly adjusted incoming timesheet array logs matrix
                    foreach (var entry in entries)
                    {
                        // Clean out identity primary keys to ensure database auto-increment generation passes cleanly
                        entry.TimeEntryId = 0;
                        await dbContext.TimeEntries.AddAsync(entry);
                    }

                    // 3. Persist transaction tracks down onto your disk drive tables instantly
                    await dbContext.SaveChangesAsync();
                    return Results.Ok(true);
                }
                catch (Exception)
                {
                    return Results.Ok(false);
                }
            })
            .RequireAuthorization()
            .WithName("SaveDailyTimeEntriesApi")
            .WithSummary("Saves updated daily timesheet matrix items")
            .WithDescription("Scrubs out conflicting historic shift entries and saves fresh allocation rows straight to the SQL tables.");

            // 🌟 2. STATEMENT GET HANDLER: Extracts historical shift entries statelessly from your database query
            group.MapGet("/{date}/{userId}", async (
                DateTime date,
                string userId,
                [FromServices] ImirsDbContext dbContext) =>
            {
                // Pulls data straight from your Entity Framework context in memory without middleman brokers!
                var results = await dbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == date.Date && e.UserId == userId)
                    .OrderBy(e => e.TimeEntryId)
                    .ToListAsync();

                return Results.Ok(results);
            })
            .RequireAuthorization()
            .WithName("GetDailyTimeEntriesApi")
            .WithSummary("Retrieves a user's logged daily time allocations")
            .WithDescription("Queries direct database tables for records matching the exact filter parameter properties sequence.");
        }
    }
}
