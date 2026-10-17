using cdotapp.Features.TimeEntries.Commands;
using cdotapp.Features.TimeEntries.Queries;

using MediatR;

using Microsoft.AspNetCore.Mvc;

namespace cdotweb.Endpoints
{
    public static class TimeEntryEndpoints
    {
        public static void MapTimeEntryEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/time-entries");

            group.MapPost("/", async ([FromBody] SaveDailyTimeEntriesCommand command, IMediator mediator) =>
            {
                bool isSaved = await mediator.Send(command);
                return Results.Ok(isSaved);
            });

            group.MapGet("/{date}/{userId}", async (DateTime date, string userId, IMediator mediator) =>
            {
                var results = await mediator.Send(new GetDailyTimeEntriesQuery(date, userId));
                return Results.Ok(results);
            });
        }
    }
}
