using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace Application.Features.Companies.Queries
{
    public class GetAllCompaniesHandler : IRequestHandler<GetAllCompaniesQuery, IEnumerable<CompanyDto>>
    {
        private readonly ImirsDbContext _db;

        public GetAllCompaniesHandler(ImirsDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<CompanyDto>> Handle(GetAllCompaniesQuery request, CancellationToken cancellationToken)
        {
            return await _db.Companies
                 .AsNoTracking()
                 .OrderBy(c => c.CompanyName)
                 .Select(c => new CompanyDto(c.CompanyId, c.CompanyName, c.Multiplier))
                 .ToListAsync(cancellationToken);
        }
    }
}