using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;

using Shared.Models;       // Resolves ApplicationUser

using TwoFaNET10.Services; // Resolves IPasskeyService

namespace TwoFaNET10.Components.Pages;

public partial class Login : ComponentBase
{
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    // 🌟 THE FIX: Inject your business services directly into the UI component layer
    [Inject] private IPasskeyService PasskeyService { get; set; } = default!;
    [Inject] private UserManager<ApplicationUser> UserManager { get; set; } = default!;
    [Inject] private IHttpContextAccessor HttpContextAccessor { get; set; } = default!;
    [Inject]
    private HttpClient Http { get; set; } = default!;
    [SupplyParameterFromForm] public LoginRequest LoginModel { get; set; } = new();
    [SupplyParameterFromForm] public TwoFactorRequest TwoFactorModel { get; set; } = new();
    [SupplyParameterFromForm] public bool IsTwoFactorRequired { get; set; } = false;

    public bool ShowTwoFactorScreen => IsTwoFactorRequired;
    protected string ResultMessage { get; set; } = string.Empty;
    protected string ResultClass { get; set; } = string.Empty;
    protected string PasskeyAssertionJson { get; set; } = string.Empty;

    protected override void OnInitialized()
    {
        LoginModel ??= new();
        TwoFactorModel ??= new();

        var uri = Navigation.ToAbsoluteUri(Navigation.Uri);
        var queryParameters = QueryHelpers.ParseQuery(uri.Query);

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

        if (queryParameters.TryGetValue("error", out var errorMsg))
        {
            var errorStr = errorMsg.ToString();
            ResultClass = "alert-danger";

            if (errorStr == "InvalidCredentials")
            {
                ResultMessage = "❌ Invalid email address or password parameter configuration.";
            }
            else if (errorStr == "PasskeyLoginFailed")
            {
                ResultMessage = "❌ Passkey authorization signature mismatched or verification expired.";
            }
            else if (errorStr == "SessionExpired")
            {
                ResultMessage = "❌ Tracking session missing or expired. Please refresh and try again.";
            }
            else if (errorStr.Contains("InvalidToken"))
            {
                IsTwoFactorRequired = true;
                ResultMessage = "❌ Invalid security validation token. Please verify your code and retry.";
            }
            else
            {
                ResultMessage = $"❌ Authentication Verification Error: {errorStr}";
            }
        }
    }

    protected async Task LoginWithPasskey()
    {
        if (string.IsNullOrEmpty(LoginModel.Email))
        {
            ResultClass = "alert-warning";
            ResultMessage = "⚠️ Please provide your Email Address first to retrieve your registered device passkey.";
            return;
        }

        try
        {
            ResultClass = "alert-info";
            ResultMessage = "Contacting identity context registry...";
            StateHasChanged();

            // 🌟 THE FIX: Bypasses local service execution loops completely.
            // Hit your anonymous options endpoint over the local network instead!
            // This lets Kestrel safely handle session contexts outside the Blazor WebSocket channel boundary.
            var encodedEmail = System.Net.WebUtility.UrlEncode(LoginModel.Email);
            var optionsResponse = await Http.PostAsync($"/api/auth/passkey-login-options?email={encodedEmail}", null);

            if (!optionsResponse.IsSuccessStatusCode)
            {
                throw new Exception("Account verification tracking lookup mismatch or missing passkey profile registration.");
            }

            // Read the options JSON string directly from the response stream body
            string rawOptionsJson = await optionsResponse.Content.ReadAsStringAsync();

            // Parse the library's JSON schema so the front-end reads it cleanly
            using var jsonDocument = System.Text.Json.JsonDocument.Parse(rawOptionsJson);
            var rootElement = jsonDocument.RootElement;

            System.Text.Json.JsonElement finalizedPayload = rootElement.TryGetProperty("publicKey", out _)
                ? rootElement.Clone()
                : System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(new { publicKey = rootElement })).RootElement.Clone();

            // Extract the raw challenge string natively out of the JSON response payload context pass
            string rawChallengeToken = string.Empty;
            if (rootElement.TryGetProperty("challenge", out var chalProp))
            {
                rawChallengeToken = chalProp.GetString() ?? string.Empty;
            }
            else if (rootElement.TryGetProperty("publicKey", out var pubKeyProp) && pubKeyProp.TryGetProperty("challenge", out var innerChal))
            {
                rawChallengeToken = innerChal.GetString() ?? string.Empty;
            }

            ResultMessage = "👉 Action Required: Authenticate via your device's biometric prompt screen now...";
            StateHasChanged();

            // Invoke your JavaScript interop block to capture the biometric signature
            var assertionResult = await JS.InvokeAsync<System.Text.Json.JsonElement>("passkeyInterop.login", finalizedPayload);

            ResultMessage = "Signature captured! Processing absolute browser round-trip verification context...";
            StateHasChanged();

            string serializedPayload = System.Text.Json.JsonSerializer.Serialize(assertionResult);

            // Execute the form postback. Both steps now run under the exact same session container!
            await JS.InvokeVoidAsync("passkeyInterop.submitPostback", "/api/auth/passkey-login-form-post", serializedPayload, rawChallengeToken);
        }
        catch (Exception ex)
        {
            ResultClass = "alert-danger";
            ResultMessage = $"❌ Passkey Login Interruption: {ex.Message}";
        }
    }

}
