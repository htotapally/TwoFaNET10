using MediatR;

using Shared.Models;

namespace cdotapp.Features.Sections.Queries
{
    public record GetAllSectionsQuery() : IRequest<IEnumerable<SectionDto>>;
}
