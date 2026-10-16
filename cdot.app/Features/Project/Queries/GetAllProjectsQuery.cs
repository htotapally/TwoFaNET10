using MediatR;

using Shared.Models;

namespace cdotapp.Features.Projects.Queries
{
    public record GetAllProjectsQuery() : IRequest<IEnumerable<ProjectDto>>;
}
