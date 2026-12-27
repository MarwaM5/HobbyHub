using System.Net.Sockets;
using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Hobby_Hub.Services.Email
{
    public class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger,
        IWebHostEnvironment environment)
    {
        public async Task<bool> SendAsync(
            string recipientEmail, string subject, string body, CancellationToken cancellationToken = default, string? htmlBody = null)
        {
            var smtp = options.Value;
            if (string.IsNullOrWhiteSpace(smtp.Host) || smtp.Port is < 1 or > 65535 ||
                string.IsNullOrWhiteSpace(smtp.AppPassword) ||
                !MailboxAddress.TryParse(smtp.SenderEmail, out var sender))
            {
                logger.LogWarning("Email delivery requires valid SMTP settings.");
                return false;
            }

            if (!MailboxAddress.TryParse(recipientEmail, out var recipient))
            {
                logger.LogWarning("Email delivery requires a valid recipient address.");
                return false;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(smtp.SenderName, sender.Address));
            message.To.Add(recipient);
            message.Subject = subject;
            message.Body = CreateBody(body, htmlBody);

            using var client = new SmtpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));

            try
            {
                var encryption = smtp.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
                await client.ConnectAsync(smtp.Host, smtp.Port, encryption, timeout.Token);
                await client.AuthenticateAsync(sender.Address, smtp.AppPassword, timeout.Token);
                await client.SendAsync(message, timeout.Token);
                return true;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("SMTP delivery timed out.");
                return false;
            }
            catch (Exception error) when (error is IOException or SocketException
                                            or SmtpCommandException or SmtpProtocolException
                                            or AuthenticationException or SslHandshakeException
                                            or ServiceNotConnectedException or ServiceNotAuthenticatedException)
            {
                logger.LogWarning("SMTP delivery failed ({ErrorType}).", error.GetType().Name);
                return false;
            }
        }

        // The pictures travel inside the email, so they appear even when this computer is not on the internet.
        private MimeEntity CreateBody(string text, string? html)
        {
            var builder = new BodyBuilder { TextBody = text, HtmlBody = html };
            foreach (var name in Regex.Matches(html ?? "", @"src=""cid:([\w-]+\.\w+)""").Select(match => match.Groups[1].Value).Distinct())
            {
                var path = Path.Combine(environment.WebRootPath, "shared", "assets", "email", name);
                if (File.Exists(path)) builder.LinkedResources.Add(path).ContentId = name;
            }

            return builder.ToMessageBody();
        }
    }
}
