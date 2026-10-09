using Fido2NetLib;
using TwoFaNET10.Models;

namespace TwoFaNET10.Services;

public interface IPasskeyService
{
    
    Task<CredentialCreateOptions> GetAttestationOptionsAsync(ApplicationUser user);

    Task<(bool Success, string Error)> MakeCredentialAsync(
        AuthenticatorAttestationRawResponse attestationResponse,
        ApplicationUser user,
        string? friendlyName);

    Task<AssertionOptions> GetAssertionOptionsAsync(string? username);

    Task<(bool Success, string UserId, string Error)> MakeAssertionAsync(
        AuthenticatorAssertionRawResponse assertionResponse);

    //Task<List<StoredCredential>> GetUserCredentialsAsync(string userId);

    //Task<bool> DeleteCredentialAsync(int credentialId, string userId);
}