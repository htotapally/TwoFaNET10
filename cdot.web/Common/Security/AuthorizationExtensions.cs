namespace cdotweb.Common.Security;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddDecoupledApplicationPolicies(this IServiceCollection services, IConfiguration configuration)
    {
        // 1. Bind the file root directly to our options model arrays
        var authOptions = new AppAuthorizationOptions();
        configuration.Bind(authOptions);

        services.AddAuthorization(options =>
        {
            // 2. Dynamically bind every Role configuration rule found
            foreach (var rolePolicy in authOptions.Roles)
            {
                options.AddPolicy(rolePolicy.Name, policy =>
                    policy.RequireRole(rolePolicy.Roles));
            }

            // 3. Dynamically bind every fine-grained Claim definition rule found
            foreach (var claimPolicy in authOptions.Claims)
            {
                options.AddPolicy(claimPolicy.Name, policy =>
                    policy.RequireClaim(claimPolicy.ClaimType, claimPolicy.ClaimValue));
            }
        });

        return services;
    }
}

// 📦 DYNAMIC JSON BINDING MODELS
public class AppAuthorizationOptions
{
    public List<RolePolicyConfig> Roles { get; set; } = [];
    public List<ClaimPolicyConfig> Claims { get; set; } = [];
}

public class RolePolicyConfig
{
    public string Name { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
}

public class ClaimPolicyConfig
{
    public string Name { get; set; } = string.Empty;
    public string ClaimType { get; set; } = string.Empty;
    public string ClaimValue { get; set; } = string.Empty;
}
