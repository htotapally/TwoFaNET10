using MediatR;

using Shared.Models;

namespace cdotapp.Features.Companies.Queries
{
    public record GetAllCompaniesQuery() : IRequest<IEnumerable<CompanyDto>>;

}
