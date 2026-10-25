namespace Shared.Services.Api
{
    public interface ICompanyService
    {
        /// <summary>
        /// Retrieves a comprehensive list of all corporate company entities.
        /// </summary>
        Task<List<CompanyDto>> GetAllCompaniesAsync();

        /// <summary>
        /// Retrieves all active employee profiles explicitly linked to a target company tracker ID.
        /// </summary>
        /// <param name="companyId">The unique structural identity integer for the corporate account.</param>
        Task<List<CompanyUserDto>> GetUsersByCompanyIdAsync(int companyId);
    }
}
