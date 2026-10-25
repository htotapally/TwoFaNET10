using Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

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

        /*
        // 👥 ENDPOINT 2: Fetch all staff resources registered underneath a precise company key
        group.MapGet("/{companyId:int}/users", async (int companyId, ImirsDbContext db) =>
        {
            // Verify the company actually exists first before pulling data matrices
            var companyExists = await db.Companies.AnyAsync(c => c.CompanyId == companyId);
            if (!companyExists)
            {
                return Results.NotFound($"Company with ID {companyId} could not be resolved.");
            }

            var assignedUsers = await db.Users
                .AsNoTracking()
                .Where(u => u.CompanyId == companyId)
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new CompanyUserDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.CellPhone,
                    u.AgencyName,
                    u.PayRate
                ))
                .ToListAsync();

            return Results.Ok(assignedUsers);
        })
        .WithName("GetUsersByCompany")
        .WithOpenApi();
        */
    }
}
