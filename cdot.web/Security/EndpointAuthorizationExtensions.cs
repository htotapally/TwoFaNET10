namespace cdotweb.Security;

public static class EndpointAuthorizationExtensions
{
    // Fully qualifying every single dependency forces compilation success regardless of IDE auto-clean rules
    public static Microsoft.AspNetCore.Builder.IEndpointConventionBuilder ConfigureGridAccessControl(
        this Microsoft.AspNetCore.Builder.IEndpointConventionBuilder builder,
        cdotweb.Security.AuthorizationMappingService mappingService)
    {
        builder.Add(endpointBuilder =>
        {
            // Extract the Blazor RouteAttribute definitions from the metadata collection
            var routeAttributes = endpointBuilder.Metadata.OfType<Microsoft.AspNetCore.Components.RouteAttribute>();

            foreach (var route in routeAttributes)
            {
                // Look up the required policy from your navigationmenu.json map
                var requiredPolicy = mappingService.GetRequiredPolicyForRoute(route.Template);

                if (!string.IsNullOrEmpty(requiredPolicy))
                {
                    // 🔒 Inject the security metadata attribute directly into the active endpoint definition
                    endpointBuilder.Metadata.Add(new Microsoft.AspNetCore.Authorization.AuthorizeAttribute { Policy = requiredPolicy });
                }
            }
        });

        return builder;
    }
}
