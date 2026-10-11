using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

using Shared.Models; // 👈 Regular C# compiler reads this perfectly now!

namespace TwoFaNET10.Components.Pages
{
    public partial class RegisterUser : ComponentBase
    {
        [Inject]
        protected NavigationManager Navigation { get; set; } = default!;

        [Inject]
        protected Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> UserManager { get; set; } = default!;

        protected RegisterRequest registerModel = new();
        protected EditContext? editContext;
        protected bool isSubmitting = false;
        protected string ResultMessage { get; set; } = string.Empty;
        protected string ResultClass { get; set; } = string.Empty;

        protected override void OnInitialized()
        {
            registerModel.FirstName = "";
            registerModel.LastName = "";
            registerModel.Email = "";
            registerModel.Password = "";
            registerModel.ConfirmPassword = "";
            editContext = new EditContext(registerModel);
        }

        protected async Task HandleRegistration()
        {
            if (editContext == null) return;

            if (!editContext.Validate())
            {
                ResultClass = "alert-warning";
                ResultMessage = "⚠️ Please fix validation bugs.";
                return;
            }

            isSubmitting = true;
            ResultMessage = string.Empty;

            try
            {
                var user = new ApplicationUser
                {
                    UserName = registerModel.Email,
                    Email = registerModel.Email,
                    FirstName = registerModel.FirstName,
                    LastName = registerModel.LastName,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await UserManager.CreateAsync(user, registerModel.Password);

                if (result.Succeeded)
                {
                    ResultClass = "alert-success";
                    ResultMessage = "🎉 User registered successfully inside SQL Server! Redirecting to login...";
                    StateHasChanged();
                    await Task.Delay(1500);
                    Navigation.NavigateTo("/login");
                }
                else
                {
                    ResultClass = "alert-danger";
                    ResultMessage = $"❌ Failed: {string.Join(", ", result.Errors.Select(e => e.Description))}";
                }
            }
            catch (Exception ex)
            {
                ResultClass = "alert-danger";
                ResultMessage = $"❌ Unexpected pipeline failure: {ex.Message}";
            }
            finally
            {
                isSubmitting = false;
            }
        }

        public class RegisterRequest
        {
            [Required(ErrorMessage = "First name is required")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Last name is required")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email is required")]
            [EmailAddress(ErrorMessage = "Invalid format")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            public string Password { get; set; } = string.Empty;

            [Compare("Password", ErrorMessage = "Passwords mismatch")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }
    }
}
