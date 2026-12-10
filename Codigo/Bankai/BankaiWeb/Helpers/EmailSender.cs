using Microsoft.AspNetCore.Identity.UI.Services;
using System.Net;
using System.Net.Mail;

namespace BankaiWeb.Helpers
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var host = _configuration["Smtp:Host"];
            var portText = _configuration["Smtp:Port"];
            var username = _configuration["Smtp:Username"];
            var password = _configuration["Smtp:Password"];
            var from = _configuration["Smtp:From"];

            if (string.IsNullOrWhiteSpace(host)
                || string.IsNullOrWhiteSpace(username)
                || string.IsNullOrWhiteSpace(password)
                || string.IsNullOrWhiteSpace(from)
                || !int.TryParse(portText, out var port))
            {
                _logger.LogInformation(
                    "Envio de e-mail ignorado (SMTP não configurado). Destinatário: {Email} | Assunto: {Subject} | Conteúdo: {Body}",
                    email,
                    subject,
                    htmlMessage);
                return;
            }

            var htmlComLayout = $@"
            <html lang='pt-BR'>
                <body style='font-family: Segoe UI, Roboto, sans-serif; background-color: #f8f9fa; padding: 24px; color: #1c1e21;'>
                    <div style='max-width: 560px; margin: 0 auto; background-color: #ffffff; border: 1px solid #e4e6eb; border-radius: 12px; padding: 32px;'>
                        <div style='text-align: center; margin-bottom: 24px;'>
                            <span style='font-size: 24px; font-weight: 800; letter-spacing: 1px; color: #1c1e21;'>BANKAI<span style='color: #d97706;'>WEB</span></span>
                        </div>
                        <div style='font-size: 14px; line-height: 1.6; color: #1c1e21;'>
                            {htmlMessage}
                        </div>
                        <hr style='border: none; border-top: 1px solid #e4e6eb; margin: 24px 0;' />
                        <p style='text-align: center; font-size: 12px; color: #65676b; margin: 0;'>
                            &copy; {DateTime.Now.Year} BankaiWeb — Plataforma de Serviços.
                        </p>
                    </div>
                </body>
            </html>";

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(from, "BankaiWeb"),
                Subject = subject,
                Body = htmlComLayout,
                IsBodyHtml = true
            };
            mailMessage.To.Add(email);

            using var smtpClient = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
