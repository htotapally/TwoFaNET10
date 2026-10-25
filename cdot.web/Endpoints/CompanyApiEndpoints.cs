using Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

using Shared.Models;

namespace cdotweb.Endpoints;

public static class CompanyApiEndpoints
{
    public static void MapCompanyRoutes(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/companies");

        // 🏢 ENDPOINT 1: Fetch a list of all registered corporate accounts
        group.MapGet("/", async (ImirsDbContext db) =>
        {
            var companies = await db.Companies
                .AsNoTracking()
                .OrderBy(c => c.CompanyName)
                .Select(c => new CompanyDto(
                    c.CompanyId,
                    c.CompanyName,
                    c.Multiplier,
                    c.AgencyName,
                    c.AgencyStreet,
                    c.AgencyCity,
                    c.AgencyState,
                    c.AgencyZipCode,
                    c.AgencyPhone,
                    c.AgencyPhoneExtension,
                    c.AgencyFax
                ))
                .ToListAsync();

            return Results.Ok(companies);
        })
        .WithName("GetAllCompanies")
        .WithOpenApi();

        // 👥 ENDPOINT 2: Fetch all staff resources registered underneath a precise company key
        group.MapGet("/{companyId:int}/users", async (int companyId, ImirsDbContext db) =>
        {
            // Verify the company actually exists first before pulling data matrices
            var companyExists = await db.Companies.AnyAsync(c => c.CompanyId.Equals(companyId));
            if (!companyExists)
            {
                return Results.NotFound($"Company with ID {companyId} could not be resolved.");
            }

            var assignedUsers = await db.CdotUsers
                .AsNoTracking()
                .Where(u => u.CompanyId == companyId)
                .Select(u => new CdotUserDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    $"{u.LastName}, {u.FirstName}",
                    u.CellPhone,
                    u.AgencyName,
                    u.AgencyStreet,
                    u.AgencyCity,
                    u.AgencyState,
                    u.AgencyZipCode,
                    u.AgencyPhone,
                    u.AgencyPhoneExtension,
                    u.AgencyFax,
                    u.LastLogin,
                    u.PayRate ?? 0.0,
                    u.CompanyId
                ))
                .ToListAsync();

            return Results.Ok(assignedUsers);
        })
        .WithName("GetUsersByCompany")
        .WithOpenApi();
    }
}
