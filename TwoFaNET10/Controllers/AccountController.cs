using Fido2NetLib;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TwoFaNET10.Models;
using TwoFaNET10.Models.Dtos;
using TwoFaNET10.Services;

namespace TwoFaNET10.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IPasskeyService passkeyService,
    ILogger<AccountController> logger)
    : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDtoInp model)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("User {Email} logged in.", model.Email);

            return Ok(new
            {
                Success = true,
                Message = "Login successful."
            });
        }

        if (result.RequiresTwoFactor)
        {
            return Ok(new
            {
                RequiresTwoFactor = true,
                RememberMe = model.RememberMe
            });
        }

        if (result.IsLockedOut)
        {
            return BadRequest(new
            {
                Message = "Account locked out due to multiple failed attempts. Try again later."
            });
        }

        return Unauthorized(new
        {
            Message = "Invalid email or password."
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDtoInp model)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName,
            LastName = model.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            logger.LogInformation("New user registered: {Email}", model.Email);

            return Ok(new
            {
                Success = true,
                Email = model.Email,
                Message = "User registered successfully."
            });
        }

        return BadRequest(result.Errors.Select(x => x.Description));
    }

    #region 2FA
    
    [Authorize]
    [HttpGet("2fa/setup-uri")]
    public async Task<IActionResult> Get2FaUri()
    {
        var user = await userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var key = await userManager.GetAuthenticatorKeyAsync(user);

        if (string.IsNullOrEmpty(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        var email = user.Email;

        var uri = $"otpauth://totp/TwoFaNET10:{email}?secret={key}&issuer=TwoFaNET10&digits=6";

        return Ok(new
        {
            qrUri = uri,
            secret = key
        });
    }
    
    [Authorize]
    [HttpPost("2fa/enable")]
    public async Task<IActionResult> Enable2FA([FromBody] string code)
    {
        var user = await userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var result = await userManager.VerifyTwoFactorTokenAsync(
            user,
            TokenOptions.DefaultAuthenticatorProvider,
            code);

        if (!result)
            return BadRequest("Invalid code");

        await userManager.SetTwoFactorEnabledAsync(user, true);

        return Ok(new
        {
            Success = true,
            Message = "2FA enabled"
        });
    }
    
    [HttpPost("2fa/login")]
    public async Task<IActionResult> TwoFactorLogin([FromBody] TwoFactorLoginDtoInp model)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user is null)
            return Unauthorized(new
            {
                Message = "2FA session expired."
            });

        var code = model.TwoFactorCode
            .Replace(" ", "")
            .Replace("-", "");

        var result = await signInManager.TwoFactorAuthenticatorSignInAsync(
            code,
            model.RememberMe,
            model.RememberMachine);

        if (result.Succeeded)
        {
            logger.LogInformation("User {Id} logged in with 2FA.", user.Id);

            return Ok(new
            {
                Success = true,
                Message = "2FA login successful."
            });
        }

        if (result.IsLockedOut)
        {
            return BadRequest(new
            {
                Message = "Account locked out."
            });
        }

        return Unauthorized(new
        {
            Message = "Invalid authenticator code."
        });
    }

    [HttpPost("2fa/recovery-code")]
    public async Task<IActionResult> LoginWithRecoveryCode(
        [FromBody] RecoveryCodeLoginDtoInp model)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user is null)
            return Unauthorized(new
            {
                Message = "2FA session expired."
            });

        var recoveryCode = model.RecoveryCode.Replace(" ", "");

        var result =
            await signInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);

        if (result.Succeeded)
        {
            logger.LogInformation(
                "User {Id} logged in with a recovery code.",
                user.Id);

            return Ok(new
            {
                Success = true,
                Message = "Recovery code login successful."
            });
        }

        if (result.IsLockedOut)
        {
            return BadRequest(new
            {
                Message = "Account locked out."
            });
        }

        return Unauthorized(new
        {
            Message = "Invalid recovery code."
        });
    }
    
    #endregion
    
    #region PassKey
    
    [Authorize]
    [HttpPost("passkey/attestation-options")]
    public async Task<IActionResult> GetPasskeyAttestationOptions()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
            return Unauthorized(new { Success = false, Error = "User not found." });

        var options = await passkeyService.GetAttestationOptionsAsync(user);

        return Ok(options);
    }
    
    [Authorize]
    [HttpPost("passkey/attestation-verify")]
    public async Task<IActionResult> VerifyPasskeyAttestation(
        [FromBody] CompletePasskeyRegistrationDtoInp request)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
            return Unauthorized(new { Success = false, Error = "User not found." });

        var (success, error) = await passkeyService.MakeCredentialAsync(
            request.AttestationResponse,
            user,
            request.FriendlyName);

        if (!success)
            return BadRequest(new { Success = false, Error = error });

        return Ok(new
        {
            Success = true,
            Message = "Passkey registered successfully."
        });
    }
    
    [HttpPost("passkey/assertion-options")]
    public async Task<IActionResult> GetPasskeyAssertionOptions(
        [FromBody] PasskeyAssertionRequest request)
    {
        var options = await passkeyService.GetAssertionOptionsAsync(request.Username);
        return Ok(options);
    }
    
    [HttpPost("passkey/assertion-verify")]
    public async Task<IActionResult> PasskeyAssertionVerify(
        [FromBody] AuthenticatorAssertionRawResponse assertionResponse)
    {
        var (success, userId, error) =
            await passkeyService.MakeAssertionAsync(assertionResponse);

        if (!success)
            return BadRequest(new { Success = false, Error = error });

        var user = await userManager.FindByIdAsync(userId);

        if (user is null)
            return NotFound(new { Success = false, Error = "User not found." });

        await signInManager.SignInAsync(user, false);

        return Ok(new { Success = true });
    }
    
    #endregion
    
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();

        logger.LogInformation("User logged out.");

        return Ok(new
        {
            Success = true,
            Message = "Logged out successfully."
        });
    }

    [Authorize]
    [HttpGet("checkAuth")]
    public async Task<IActionResult> checkAuthAsync()
    {
        return Ok("You are authorized");
    }
}
