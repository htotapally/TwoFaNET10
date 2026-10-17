using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;

using Shared.Models;

namespace TwoFaNET10.Components.Pages;

public partial class Login : ComponentBase
{
    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [SupplyParameterFromForm]
    public LoginRequest LoginModel { get; set; } = new();

    [SupplyParameterFromForm]
    public TwoFactorRequest TwoFactorModel { get; set; } = new();

    [SupplyParameterFromForm]
    public bool IsTwoFactorRequired { get; set; } = false;

    // Reads the state safely without breaking UI layout templates
    public bool ShowTwoFactorScreen => IsTwoFactorRequired;

    protected string ResultMessage { get; set; } = string.Empty;
    protected string ResultClass { get; set; } = string.Empty;

    protected override void OnInitialized()
    {
        // 1. Always ensure models are initialized safely
        LoginModel ??= new();
        TwoFactorModel ??= new();

        var uri = Navigation.ToAbsoluteUri(Navigation.Uri);
        var queryParameters = QueryHelpers.ParseQuery(uri.Query);

        // 2. Catch the server redirect if 2FA verification was triggered by the API
        if (queryParameters.TryGetValue("requires2fa", out var requires2fa) && requires2fa == "true")
        {
            IsTwoFactorRequired = true;
            ResultClass = "alert-info";
            ResultMessage = "🔒 A fresh 6-digit pin was dispatched to your email profile box!";

            if (queryParameters.TryGetValue("email", out var emailVal))
            {
                LoginModel.Email = emailVal.ToString();
            }
            return;
        }

        // 3. Process common error states thrown from your minimal API layer
        if (queryParameters.TryGetValue("error", out var errorMsg))
        {
            var errorStr = errorMsg.ToString();
            ResultClass = "alert-danger";

            if (errorStr == "InvalidCredentials")
            {
                ResultMessage = "❌ Invalid email address or password parameter configuration.";
            }
            else if (errorStr.Contains("InvalidToken"))
            {
                IsTwoFactorRequired = true; // Keep them locked on Panel 2
                ResultMessage = "❌ Invalid security validation token. Please verify your code and retry.";
            }
            else
            {
                ResultMessage = $"❌ Authentication Verification Error: {errorStr}";
            }
        }
    }
}
