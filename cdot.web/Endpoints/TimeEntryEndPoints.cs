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

            // 1. POST Endpoint: Saves daily matrix arrays
            group.MapPost("/", async (
                [FromBody] List<TimeEntry> entries,
                [FromServices] ImirsDbContext dbContext) =>
            {
                if (entries == null || !entries.Any()) return Results.Ok(false);

                try
                {
                    var targetDate = entries.First().EntryDate;
                    var targetUserId = entries.First().UserId;

                    var existingRecords = await dbContext.TimeEntries
                        .Where(e => e.EntryDate.Date == targetDate.Date && e.UserId == targetUserId)
                        .ToListAsync();

                    if (existingRecords.Any())
                    {
                        dbContext.TimeEntries.RemoveRange(existingRecords);
                    }

                    foreach (var entry in entries)
                    {
                        entry.TimeEntryId = 0;
                        await dbContext.TimeEntries.AddAsync(entry);
                    }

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

            // 2. GET Endpoint: Retrieves exact daily shift rows
            group.MapGet("/{date}/{userId}", async (
                DateTime date,
                string userId,
                [FromServices] ImirsDbContext dbContext) =>
            {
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

            group.MapGet("/weekly/{date}/{userId}", async (
                DateTime date,
                string userId,
                [FromServices] ImirsDbContext dbContext) =>
            {
                int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
                DateTime startOfWeek = date.AddDays(-1 * diff).Date;
                DateTime endOfWeek = startOfWeek.AddDays(7).Date;

                // Extracts matching relational tracking rows straight via SQL range scanning
                var results = await dbContext.TimeEntries
                    .Where(e => e.UserId == userId &&
                                e.EntryDate.Date >= startOfWeek &&
                                e.EntryDate.Date < endOfWeek) //
                    .OrderBy(e => e.EntryDate)
                    .ThenBy(e => e.TimeEntryId)
                    .ToListAsync();

                return Results.Ok(results);
            })
            .RequireAuthorization()
            .WithName("GetWeeklyTimeEntriesApi")
            .WithSummary("Retrieves a user's chronological weekly logged hours matrix")
            .WithDescription("Calculates a clean Monday baseline from the provided target date token and queries full chronological range logs.");
        }
    }
}
