using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting; // 🌟 THE CURE: Pulls in WebAssemblyHostBuilder!

namespace fdotwebapp
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // 🚀 Now compiles flawlessly without any missing reference context errors!
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            // 1. Registers the stateless network client channel for WebAssembly
            builder.Services.AddScoped(sp => new HttpClient
            {
                BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
            });

            // 2. The core authorization engines for the browser context
            builder.Services.AddAuthorizationCore();
            builder.Services.AddCascadingAuthenticationState();
            builder.Services.AddScoped<AuthenticationStateProvider, AnonymousAuthenticationStateProvider>();

            await builder.Build().RunAsync();
        }
    }
}
