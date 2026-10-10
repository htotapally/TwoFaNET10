using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Shared.Models;
using Shared.Services;
using System.ComponentModel.DataAnnotations;
using TwoFaNET10.Models;
using System.Net.Mail;

namespace TwoFaNET10.Components.Pages;

public partial class Login : ComponentBase
{
    [Inject] protected SignInManager<ApplicationUser> SignInManager { get; set; } = default!;
    [Inject] protected UserManager<ApplicationUser> UserManager { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    // Inside Login.razor.cs

    [Inject]
    protected IEmailService EmailService { get; set; } = default!;


    [SupplyParameterFromForm]
    public LoginRequest LoginModel { get; set; } = new();

    [SupplyParameterFromForm]
    public TwoFactorRequest TwoFactorModel { get; set; } = new();

    // Inside Login.razor.cs

    // 1. This parameter tracks the state securely across Static SSR form submissions
    [SupplyParameterFromForm]
    public bool IsTwoFactorRequired { get; set; } = false;

    // 2. This dynamic property reads the state safely without breaking C# initialization rules
    public bool ShowTwoFactorScreen => IsTwoFactorRequired;

    protected string ResultMessage { get; set; } = string.Empty;
    protected string ResultClass { get; set; } = string.Empty;

    // Inside Login.razor.cs

    protected override void OnInitialized()
    {
        // 3. Force-restore models if Blazor set them to null during decoupled form posts
        LoginModel ??= new();
        TwoFactorModel ??= new();

        if (string.IsNullOrEmpty(LoginModel.Email))
        {
            LoginModel.Email = "";
            LoginModel.Password = "";
        }

        var uri = Navigation.ToAbsoluteUri(Navigation.Uri);
        if (Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query).TryGetValue("error", out var errorMsg))
        {
            ResultClass = "alert-danger";
            ResultMessage = $"❌ Verification Error: {errorMsg}";

            if (errorMsg.ToString().Contains("Token"))
            {
                IsTwoFactorRequired = true;
            }
        }
    }


    protected async Task HandleLogin()
    {
        ResultMessage = string.Empty;

        var targetUser = await UserManager.FindByEmailAsync(LoginModel.Email);
        if (targetUser == null)
        {
            ResultClass = "alert-danger";
            ResultMessage = "❌ Invalid login attempt. User not found.";
            return;
        }

        var checkPassword = await SignInManager.CheckPasswordSignInAsync(targetUser, LoginModel.Password, lockoutOnFailure: true);

        // Inside Login.razor.cs -> HandleLogin()

        if (checkPassword.Succeeded)
        {
            if (targetUser.TwoFactorEnabled)
            {
                IsTwoFactorRequired = true;

                // ✨ GENERATE VIA INJECTED KEY: Use your specific registration string name
                string emailToken = await UserManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");

                // Deliver the token via your email service layout
                string emailBody = $"<h3>Verification Code</h3><p>Your security layout pin code is: <b>{emailToken}</b></p>";
                var message = new MailMessage
                {
                    From = new MailAddress("htotapally@interraservices.com"),
                    Subject = "Security Login Code",
                    Body = emailBody,
                    IsBodyHtml = true
                };

                message.To.Add("htotapally@yahoo.com");

                ResultClass = "alert-info";
                ResultMessage = "A fresh 6-digit pin was dispatched to your email profile box!";

                // Inside TwoFaNET10\Components\Pages\Login.razor.cs

                // ❌ CHANGE THIS BROKEN LINE:
                // await EmailService.SendEmailAsync(message, "://amazonaws.com");

                // 🌟 TO THIS CORRECT AWS HOST STRING:
                await EmailService.SendEmailAsync(message, "email-smtp.us-east-1.amazonaws.com");


                StateHasChanged();
                return;
            }

            /*
            if (targetUser.TwoFactorEnabled)
            {
                IsTwoFactorRequired = true;

                // 1. Get the actual saved Base32 token key string from your user entity column
                // (Assuming your column property name matches your schema row definition)
                string? rawSecretKey = await UserManager.GetAuthenticatorKeyAsync(targetUser);

                string debugDisplay = "No Key Setup Found";

                if (!string.IsNullOrEmpty(rawSecretKey))
                {
                    // 2. Generate a valid 6-digit TOTP code using your custom service or manual clock computation
                    // Alternatively, print the raw key out so you can type it straight into an online tester/app:
                    debugDisplay = rawSecretKey;
                }

                ResultClass = "alert-info";
                ResultMessage = $"Password confirmed! [DEBUG ONLY] Raw Token Key: {debugDisplay}";

                StateHasChanged();
                return;
            }
            */

            Navigation.NavigateTo($"/api/auth/login-bypass-direct?email={LoginModel.Email}", forceLoad: true);
        }
        else if (checkPassword.RequiresTwoFactor)
        {
            IsTwoFactorRequired = true;
            ResultClass = "alert-info";
            ResultMessage = "Password confirmed! Please input your 6-digit authenticator code.";
        }
        else
        {
            ResultClass = "alert-danger";
            ResultMessage = "❌ Invalid password credential parameters.";
        }
    }

    // Inside Login.razor.cs -> HandleTwoFactorVerification()

    protected async Task HandleTwoFactorVerification()
    {
        ResultMessage = string.Empty;

        var targetUser = await UserManager.FindByEmailAsync(LoginModel.Email);
        if (targetUser == null)
        {
            ResultClass = "alert-danger";
            ResultMessage = "❌ Session lost. Please refresh and retry.";
            return;
        }

        var cleanCode = TwoFactorModel.TwoFactorCode.Replace(" ", "").Replace("-", "");

        // ✨ THE REDIRECT ROUTING FIX: Direct the redirector link parameters to match your custom token name definition
        Navigation.NavigateTo($"/api/auth/login-2fa-form-redirect?email={LoginModel.Email}&code={cleanCode}", forceLoad: true);
    }


    // Inside Login.razor.cs

    // 1. Ensure this is public or protected so your EditForm can see it!
    public async Task HandleFormSubmit()
    {
        if (!IsTwoFactorRequired)
        {
            await HandleLogin();
        }
        else
        {
            await HandleTwoFactorVerification();
        }
    }

}
