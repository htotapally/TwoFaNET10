using Infrastructure.Data;

using MediatR;

using Microsoft.EntityFrameworkCore;

namespace cdotapp.Features.Companies.Commands;

public record UpdateCompanyCommand(int CompanyId, string CompanyName) : IRequest<bool>;

public class UpdateCompanyCommandHandler(ImirsDbContext db) : IRequestHandler<UpdateCompanyCommand, bool>
{
    public async Task<bool> Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await db.Companies
            .FirstOrDefaultAsync(c => c.CompanyId == request.CompanyId, cancellationToken);

        if (company == null)
        {
            return false; // Record not found
        }

        // Apply string updates safely
        company.CompanyName = request.CompanyName;

        // Save modifications to the context pipeline
        var affectedRows = await db.SaveChangesAsync(cancellationToken);
        return affectedRows > 0;
    }
}