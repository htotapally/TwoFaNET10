using MediatR;

using Shared.Models;

namespace Application.Features.Companies.Queries
{
    public record GetAllCompaniesQuery() : IRequest<IEnumerable<CompanyDto>>;

}
