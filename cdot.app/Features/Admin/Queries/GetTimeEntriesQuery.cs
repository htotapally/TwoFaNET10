using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotapp.Features.Admin.Queries;

public record GetTimeEntriesQuery : IRequest<List<TimeEntryDto>>;

public class GetTimeEntriesQueryHandler(ImirsDbContext db) : IRequestHandler<GetTimeEntriesQuery, List<TimeEntryDto>>
{
    public async Task<List<TimeEntryDto>> Handle(GetTimeEntriesQuery request, CancellationToken cancellationToken)
    {
        return await db.TimeEntries
            .AsNoTracking()
            .OrderByDescending(t => t.EntryDate)
            .Select(t => new TimeEntryDto
            {
                TimeEntryId = t.TimeEntryId,
                EntryDate = t.EntryDate,
                UserId = t.UserId,
                ProjectId = t.ProjectId,
                Section = t.Section,
                Task = t.Task,
                Subtask = t.Subtask,
                VehicleUse = t.VehicleUse,
                HoursWorked = t.HoursWorked,
                OtHoursWorked = t.OtHoursWorked,
                Comments = t.Comments,
                DateTimeEntered = t.DateTimeEntered,
                DateSubmitted = t.DateSubmitted,
                DateApproved = t.DateApproved,
                ApprovedBy = t.ApprovedBy,
                AdminComments = t.AdminComments,
                Status = t.Status,
                FirstName = t.FirstName,
                LastName = t.LastName,
                CompanyName = t.CompanyName
            })
            .ToListAsync(cancellationToken);
    }
}