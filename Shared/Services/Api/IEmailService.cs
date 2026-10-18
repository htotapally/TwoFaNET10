namespace Shared.Services.Api
{
    public interface IEmailService
    {
        string Host { get; }

        int Port { get; }

        string Username { get; }

        string Password { get; }

        Task SendEmailAsync(string emailToken, string toEmail);
    }
}
