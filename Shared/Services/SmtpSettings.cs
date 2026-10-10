namespace TwoFaNET10.Shared.Models;

public record SmtpSettings(
    string UserName,
    string Password,
    string Host,
    int Port,
    bool EnableSSL,
    string From
)
{
    public SmtpSettings() : this(string.Empty, string.Empty, string.Empty, 587, true, string.Empty)
    {
    }
}
