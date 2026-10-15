using cdotweb.Models;

namespace cdotweb.Security;

public class AuthorizationMappingService
{
    private readonly Dictionary<string, string> _routePolicyMap = new(StringComparer.OrdinalIgnoreCase);

    public AuthorizationMappingService(IConfiguration configuration)
    {
        var menuItems = new List<NavItem>();
        configuration.GetSection("Menu").Bind(menuItems);

        // Flatten menu items and sub-items into a high-speed route dictionary lookup cache
        foreach (var item in menuItems)
        {
            if (!string.IsNullOrWhiteSpace(item.Policy) && !string.IsNullOrWhiteSpace(item.Href) && item.Href != "#")
            {
                _routePolicyMap[item.Href] = item.Policy;
            }

            foreach (var subItem in item.SubItems)
            {
                // If a sub-item inherits from a parent menu policy block or defines its own
                var policy = !string.IsNullOrWhiteSpace(item.Policy) ? item.Policy : null;
                if (policy != null && !string.IsNullOrWhiteSpace(subItem.Href) && subItem.Href != "#")
                {
                    _routePolicyMap[subItem.Href] = policy;
                }
            }
        }
    }

    public string? GetRequiredPolicyForRoute(string urlPath)
    {
        // Cleans up route paths (e.g., stripping trailing slashes or queries)
        var cleanedPath = urlPath.Split('?')[0].TrimEnd('/');
        if (string.IsNullOrEmpty(cleanedPath)) cleanedPath = "/";

        _routePolicyMap.TryGetValue(cleanedPath, out var policy);
        return policy;
    }
}
