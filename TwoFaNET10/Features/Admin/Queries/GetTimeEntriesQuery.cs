using MediatR;
using Microsoft.EntityFrameworkCore;
using TwoFaNET10.Data;

namespace TwoFaNET10.Features.Admin.Queries;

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
    string Status
);


public class GetTimeEntriesQueryHandler(ImirsDbContext db) : IRequestHandler<GetTimeEntriesQuery, List<TimeEntryDto>>
{
    public async Task<List<TimeEntryDto>> Handle(GetTimeEntriesQuery request, CancellationToken cancellationToken)
    {
        return await db.TimeEntries
            .AsNoTracking() // ⚡ Critical performance optimization for read-only tracking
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
                t.Status
            ))
            .ToListAsync(cancellationToken);
    }
}
