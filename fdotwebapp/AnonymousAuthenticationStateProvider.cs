using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;

namespace fdotwebapp
{
    // 🌟 THE UNBLOCKER: Feeds a safe, anonymous identity principal straight into your 
    // client thread framework, preventing your WebAssembly runtime from throwing fatal injection loops!
    public class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
            return Task.FromResult(new AuthenticationState(anonymous));
        }
    }
}
