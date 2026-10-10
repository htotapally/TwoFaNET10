using Shared.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Text;
using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.Hosting;


namespace Shared.Services
{
    public class SesEmailService : IEmailService
    {
        // TODO: best practices/code review pls - use constructor here or do just do computed properties?
        private static readonly string[] NonProdDomainNames = { "localhost" };

        private static readonly string[] ProdDomainNames = { "usainterra", "interraone", "i-mirs" };

        private readonly string _host;

        private readonly int _port;
        
        private readonly string _username;
        
        private readonly string _password;

        private readonly string _from;

        public SesEmailService(string host, int port, string from, string username, string password)
        {
            _host = host;
            _port = port;
            _from = from;
            _username = username;
            _password = password;
        }

        /// <summary>
        ///  Amazon SES SMTP endpoint
        /// </summary>
        public string Host { get { return _host; } }

        public int Port { get { return _port; } }

        public string Username { get { return _username; } }

        public string Password { get { return _password; } }

        public async Task SendEmailAsync(string emailToken, string toEmail)
        {
            var mailMessage = BuildMailMessage(emailToken, toEmail);
            using (var client = new SmtpClient(_host, _port))
            {
                client.Credentials = new NetworkCredential(_username, _password);
                client.EnableSsl = true;

                await client.SendMailAsync(mailMessage);
            }
        }

        private MailMessage BuildMailMessage(string emailToken, string toEmail)
        {
            var mailMessage = new MailMessage();
            mailMessage.Subject = "Security Login Code";
            mailMessage.Body = $"<h3>Verification Code</h3><p>Your security layout pin code is: <b>{emailToken}</b></p>";
            mailMessage.IsBodyHtml = true;
            mailMessage.From = new MailAddress(_from);
            mailMessage.To.Add(toEmail);
            return mailMessage;
        }
    }
}
