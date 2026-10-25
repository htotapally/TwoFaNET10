namespace cdotapp.Features.Lookups;

using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using cdotapp.Features.Accounts.Queries;
using cdotapp.Features.Projects.Queries;
using cdotapp.Features.Sections.Queries;
using cdotapp.Features.Tasks.Queries;

using MediatR;

using Microsoft.AspNetCore.Components;

using Shared.Services.Api;

public class GetFilterLookupsQueryHandler : IRequestHandler<GetFilterLookupsQuery, FilterLookupContainerDto>
{
    [Inject] protected ICompanyService CompanyService { get; set; } = default!;

    private readonly ISender _mediator;

    public GetFilterLookupsQueryHandler(ISender mediator)
    {
        _mediator = mediator;
    }

    public async Task<FilterLookupContainerDto> Handle(GetFilterLookupsQuery request, CancellationToken cancellationToken)
    {
        // Fetch all datasets concurrently or sequentially via MediatR
        var existingCompanies = await CompanyService.GetAllCompaniesAsync();
        var existingProjects = await _mediator.Send(new GetAllProjectsQuery(), cancellationToken);
        var existingSections = await _mediator.Send(new GetAllSectionsQuery(), cancellationToken);
        var existingTasks = await _mediator.Send(new GetAllTasksQuery(), cancellationToken);
        var existingUsers = await _mediator.Send(new GetUsersQuery(), cancellationToken);

        // Map data arrays cleanly into your standard int-based LookupItemDto UI lists
        var companyLookups = existingCompanies
            .Select(c => new LookupItemDto(c.CompanyId.ToString(), c.CompanyName))
            .ToList();

        var projectLookups = existingProjects
            .Select(p => new LookupItemDto(p.ProjectId, p.ProjectName))
            .ToList();

        var sectionLookups = existingSections
            .Select(s => new LookupItemDto(s.SectionId.ToString(), s.SectionName))
            .ToList();

        var taskLookups = existingTasks
            .Select(t => new LookupItemDto(t.TaskId.ToString(), t.TaskName)) // 🆕 Map tasks
            .ToList();

        var userLookups = existingUsers
            .Select(u => new LookupItemDto(u.Id.ToString(), u.LastName + ", " + u.FirstName))
            .ToList();

        // Package up your finished container data container
        var container = new FilterLookupContainerDto(
            Companies: companyLookups,
            Projects: projectLookups,
            Sections: sectionLookups,
            Tasks: taskLookups,
            Users: userLookups
        );

        return container;
    }
}
