using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotapp.Features.Tasks.Queries
{
    public class GetAllTasksHandler : IRequestHandler<GetAllTasksQuery, IEnumerable<TaskDto>>
    {
        private readonly ImirsDbContext _db;

        public GetAllTasksHandler(ImirsDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<TaskDto>> Handle(GetAllTasksQuery request, CancellationToken cancellationToken)
        {
            return await _db.TaskItems
                 .AsNoTracking()
                 .OrderBy(t => t.TaskName)
                 .Select(t => new TaskDto(t.TaskId, t.TaskName, t.DeptId))
                 .ToListAsync(cancellationToken);
        }
    }
}
