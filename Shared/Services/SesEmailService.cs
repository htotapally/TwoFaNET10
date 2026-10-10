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

        public SesEmailService(string host, int port, string username, string password)
        {
            _host = host;
            _port = port;
            _username = username;
            _password = password;
        }

        /// <summary>
        ///  Amazon SES SMTP endpoint
        /// </summary>
        public string Host { get { return _host; } }

        /// We are choosing port 587 because we will use STARTTLS to encrypt the connection. 
        //  TODO: verify 
        public int Port { get { return _port; } }

        public string Username { get { return _username; } }

        public string Password { get { return _password; } }

        public async Task SendEmailAsync(MailMessage mailMessage, string hostName = null)
        {
            using (var client = new SmtpClient(hostName, _port))
            {
                client.Credentials = new NetworkCredential(_username, _password);

                // Use SSL when accessing Amazon SES. The SMTP session will begin on an unencrypted connection,
                // and then the client will issue a STARTTLS command to upgrade to an encrypted connection using SSL.
                client.EnableSsl = true;

                await client.SendMailAsync(mailMessage);
            }
        }
    }
}
