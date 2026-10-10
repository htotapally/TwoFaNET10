using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text;

namespace Shared.Services
{
    public interface IEmailService
    {
        string Host { get; }

        int Port { get; }

        string Username { get; }

        string Password { get; }

        Task SendEmailAsync(MailMessage mailMessage, string hostName = null);
    }
}
