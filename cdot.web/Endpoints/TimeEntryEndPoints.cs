using cdotapp.Features.TimeEntries.Commands;

using MediatR;

using Microsoft.AspNetCore.Mvc;

namespace cdotweb.Endpoints
{
    public static class TimeEntryEndpoints
    {
        public static void MapTimeEntryEndpoints(this IEndpointRouteBuilder app)
        {
            // Group the routes under a common prefix for cleaner organization
            var group = app.MapGroup("/api/time-entries");

            // 1. Direct POST Command Endpoint
            group.MapPost("/", async ([FromBody] SaveDailyTimeEntriesCommand command, IMediator mediator) =>
            {
                bool isSaved = await mediator.Send(command);
                return Results.Ok(isSaved);
            });

            // 2. Example GET Query Endpoint (If you have a GetDailyTimeEntriesQuery)
            // group.MapGet("/{date}", async (DateTime date, IMediator mediator) =>
            // {
            //     var results = await mediator.Send(new GetDailyTimeEntriesQuery(date));
            //     return Results.Ok(results);
            // });
        }
    }
}
