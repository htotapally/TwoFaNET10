using System.Net.Http.Json;

using Shared.McpInfrastructure.Mcp;

namespace Shared.Services.Api
{
    public class CompanyService : ICompanyService
    {
        private readonly HttpClient _httpClient;

        // The constructor injects the pre-configured HttpClient from your Blazor program setup
        public CompanyService(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        [McpTool("get_all_companies", "Retrieves a complete list of all registered corporate accounts.")]
        public async Task<List<CompanyDto>> GetAllCompaniesAsync()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<CompanyDto>>("api/companies");
                return response ?? new List<CompanyDto>();
            }
            catch (Exception ex)
            {
                // Logs connection data errors safely to the browser diagnostic heap
                System.Diagnostics.Debug.WriteLine($"Error fetching company registry dataset matrices: {ex.Message}");
                return new List<CompanyDto>();
            }
        }

        public async Task<List<CompanyUserDto>> GetUsersByCompanyIdAsync(int companyId)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<CompanyUserDto>>($"api/companies/{companyId}/users");
                return response ?? new List<CompanyUserDto>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error resolving employee assignments under company key context layer ({companyId}): {ex.Message}");
                return new List<CompanyUserDto>();
            }
        }
    }
}
