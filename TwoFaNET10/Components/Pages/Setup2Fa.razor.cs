using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

using QRCoder;

using Shared.Models;

namespace TwoFaNET10.Components.Pages
{
    public partial class Setup2Fa : ComponentBase
    {
        [Inject] protected NavigationManager Navigation { get; set; } = default!;
        [Inject] protected UserManager<ApplicationUser> UserManager { get; set; } = default!;

        protected ApplicationUser? user;
        protected bool isAlreadyEnabled = false;
        protected bool isSubmitting = false;

        protected string SharedKey { get; set; } = string.Empty;
        protected string QrCodeBase64 { get; set; } = string.Empty;
        protected string StatusMessage { get; set; } = string.Empty;
        protected string StatusClass { get; set; } = string.Empty;

        protected VerificationRequest verificationModel = new();

        [CascadingParameter]
        private Task<AuthenticationState>? AuthState { get; set; }

        protected override async Task OnInitializedAsync()
        {
            if (AuthState == null) return;

            var authState = await AuthState;
            if (authState.User.Identity is { IsAuthenticated: true })
            {
                user = await UserManager.FindByNameAsync(authState.User.Identity.Name!);
                if (user != null)
                {
                    isAlreadyEnabled = user.TwoFactorEnabled;

                    if (!isAlreadyEnabled)
                    {
                        await LoadTwoFactorParameters(user);
                    }
                }
            }
            else
            {
                Navigation.NavigateTo("/login");
            }
        }

        private async Task LoadTwoFactorParameters(ApplicationUser targetUser)
        {
            if (string.IsNullOrEmpty(targetUser.SecurityStamp))
            {
                await UserManager.UpdateSecurityStampAsync(targetUser);
            }

            SharedKey = await UserManager.GetAuthenticatorKeyAsync(targetUser);
            if (string.IsNullOrEmpty(SharedKey))
            {
                await UserManager.ResetAuthenticatorKeyAsync(targetUser);
                SharedKey = await UserManager.GetAuthenticatorKeyAsync(targetUser);
            }

            var appName = "TwoFactorAuthNet10";
            var uri = $"otpauth://totp/{appName}:{targetUser.Email}?secret={SharedKey}&issuer={appName}&digits=6";

            try
            {
                var logPath = Path.Combine(AppContext.BaseDirectory, "../../../2fa_test_output.txt");
                var fileContent = $@"=========================================
2FA LOGGING PARAMS FOR TESTING PURPOSES
Generated At: {DateTime.Now}
=========================================
User Email: {targetUser.Email}
Secret Key: {SharedKey}
Full OTP URI: {uri}
=========================================
";
                await File.WriteAllTextAsync(logPath, fileContent);
            }
            catch (Exception fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"File write error: {fileEx.Message}");
            }

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
            using var pngByteCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = pngByteCode.GetGraphic(20);

            QrCodeBase64 = Convert.ToBase64String(qrCodeBytes);
        }

        protected async Task HandleVerification()
        {
            if (user == null) return;

            isSubmitting = true;
            StatusMessage = string.Empty;

            user = await UserManager.FindByIdAsync(user.Id);
            if (user == null) return;

            var verificationCode = verificationModel.Code.Replace(" ", "").Replace("-", "");

            bool isValid = false;
            long currentTimeStep = DateTime.UtcNow.Ticks / 300000000;

            try
            {
                byte[] secretBytes = Base32Decode(SharedKey);

                for (long i = -1; i <= 1; i++)
                {
                    if (ComputeTotpCode(secretBytes, currentTimeStep + i) == verificationCode)
                    {
                        isValid = true;
                        break;
                    }
                }
            }
            catch (Exception)
            {
                isValid = false;
            }

            if (isValid)
            {
                await UserManager.SetTwoFactorEnabledAsync(user, true);

                StatusClass = "alert-success";
                StatusMessage = "🎉 Success! Two-Factor Authentication is now fully active on your account.";
                isAlreadyEnabled = true;
                StateHasChanged();

                await Task.Delay(1500);
                Navigation.NavigateTo("/", forceLoad: true);
            }
            else
            {
                byte[] secretBytes = Base32Decode(SharedKey);
                string exactServerExpectedToken = ComputeTotpCode(secretBytes, currentTimeStep);

                StatusClass = "alert-danger";
                StatusMessage = $"❌ Token Mismatch. Your browser sent '{verificationCode}', but your app server expects '{exactServerExpectedToken}' right now. Please type '{exactServerExpectedToken}' into the box and click submit immediately before the 30s window rolls over!";
            }

            isSubmitting = false;
        }

        private byte[] Base32Decode(string base32)
        {
            base32 = base32.ToUpperInvariant().TrimEnd('=');
            int length = base32.Length * 5 / 8;
            byte[] result = new byte[length];
            int buffer = 0, bitsLeft = 0, index = 0;

            foreach (char c in base32)
            {
                int val = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(c);
                if (val < 0) continue;
                buffer = (buffer << 5) | val;
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    result[index++] = (byte)(buffer >> (bitsLeft - 8));
                    bitsLeft -= 8;
                }
            }
            return result;
        }

        private string ComputeTotpCode(byte[] secret, long timeStep)
        {
            byte[] timeStepBytes = BitConverter.GetBytes(timeStep);
            if (BitConverter.IsLittleEndian) Array.Reverse(timeStepBytes);

            using var hmac = new HMACSHA1(secret);
            byte[] hash = hmac.ComputeHash(timeStepBytes);
            int offset = hash[hash.Length - 1] & 0xf;
            int binaryCode = ((hash[offset] & 0x7f) << 24) |
                             ((hash[offset + 1] & 0xff) << 16) |
                             ((hash[offset + 2] & 0xff) << 8) |
                             (hash[offset + 3] & 0xff);

            int token = binaryCode % 1000000;
            return token.ToString("D6");
        }

        protected void NavigateHome() => Navigation.NavigateTo("/");

        public class VerificationRequest
        {
            [Required(ErrorMessage = "Verification token is required")]
            [RegularExpression(@"^\d{6}$", ErrorMessage = "Token must be exactly 6 numeric digits.")]
            public string Code { get; set; } = string.Empty;
        }
    }
}
