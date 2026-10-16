using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotapp.Features.Projects.Queries
{
    public class GetAllProjectsHandler : IRequestHandler<GetAllProjectsQuery, IEnumerable<ProjectDto>>
    {
        private readonly ImirsDbContext _db;

        public GetAllProjectsHandler(ImirsDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<ProjectDto>> Handle(GetAllProjectsQuery request, CancellationToken cancellationToken)
        {
            return await _db.Projects
                 .AsNoTracking()
                 .OrderBy(p => p.ProjectName)
                 .Select(p => new ProjectDto(p.ProjectId, p.ProjectName))
                 .ToListAsync(cancellationToken);
        }
    }
}
