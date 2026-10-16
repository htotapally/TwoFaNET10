using MediatR;

using Shared.Models;

namespace cdotapp.Features.Tasks.Queries
{
    public record GetAllTasksQuery() : IRequest<IEnumerable<TaskDto>>;
}
