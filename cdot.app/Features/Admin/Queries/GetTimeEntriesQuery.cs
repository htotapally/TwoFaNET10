using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace cdotapp.Features.Admin.Queries;

public record GetTimeEntriesQuery : IRequest<List<TimeEntryDto>>;

public record TimeEntryDto(
    int TimeEntryId,
    DateTime EntryDate,
    string UserId,
    string ProjectId,
    string? Section,
    string? Task,
    string? Subtask,
    string? VehicleUse,
    decimal HoursWorked,
    decimal OtHoursWorked,
    string? Comments,
    DateTime DateTimeEntered,
    DateTime? DateSubmitted,
    DateTime? DateApproved,
    string? ApprovedBy,
    string? AdminComments,
    string? Status           // 👈 FIX: Changed from string to string?
);



public class GetTimeEntriesQueryHandler(ImirsDbContext db) : IRequestHandler<GetTimeEntriesQuery, List<TimeEntryDto>>
{
    public async Task<List<TimeEntryDto>> Handle(GetTimeEntriesQuery request, CancellationToken cancellationToken)
    {
        return await db.TimeEntries
            .AsNoTracking()
            .OrderByDescending(t => t.EntryDate)
            .Select(t => new TimeEntryDto(
                t.TimeEntryId,
                t.EntryDate,
                t.UserId,
                t.ProjectId,
                t.Section,
                t.Task,
                t.Subtask,
                t.VehicleUse,
                t.HoursWorked,
                t.OtHoursWorked,
                t.Comments,
                t.DateTimeEntered,
                t.DateSubmitted,
                t.DateApproved,
                t.ApprovedBy,
                t.AdminComments,
                t.Status // 👈 This will now map cleanly without throwing SqlNullValueException
            ))
            .ToListAsync(cancellationToken);
    }
}