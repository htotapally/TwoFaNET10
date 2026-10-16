using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotapp.Features.Sections.Queries
{
    public class GetAllSectionsHandler : IRequestHandler<GetAllSectionsQuery, IEnumerable<SectionDto>>
    {
        private readonly ImirsDbContext _db;

        public GetAllSectionsHandler(ImirsDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<SectionDto>> Handle(GetAllSectionsQuery request, CancellationToken cancellationToken)
        {
            return await _db.Sections
                 .AsNoTracking()
                 .OrderBy(s => s.Section) // Maps to your [Section] column
                 .Select(s => new SectionDto(s.SectionId, s.Section, s.DeptId))
                 .ToListAsync(cancellationToken);
        }
    }
}
