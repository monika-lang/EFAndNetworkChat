using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Net;

using MailKit.Net.Smtp;
using MimeKit;

namespace SMTPExample
{
    public class MailSender
    {
        private readonly SmtpConfig smtpConfig;
        public MailSender(SmtpConfig smtpConfig)
        {
            this.smtpConfig = smtpConfig;
        }
        public async Task<bool> Send(string mailTemplate, string userEmail, string code)
        {
            string[] filenames =
            {
                mailTemplate,
                mailTemplate+".html"
            };
            string template = string.Empty;
            foreach (var filename in filenames)
            {
                if (File.Exists(filename))
                {
                    template = File.ReadAllText(filename);
                    break;
                }
            }
            if (string.IsNullOrEmpty(template)) throw new ArgumentException($"Mail template '{mailTemplate}' is not exist");

            template = template.Replace("{{code}}", code);
            // налаштування SMTP-клієнта
            using SmtpClient smtpClient = new();

            await smtpClient.ConnectAsync(smtpConfig.Host, smtpConfig.Port, MailKit.Security.SecureSocketOptions.SslOnConnect);

            await smtpClient.AuthenticateAsync(smtpConfig.Email, smtpConfig.Password);

            using var mailMessage = new MimeMessage();
            mailMessage.From.Add(new MailboxAddress("ourcoolTeam", smtpConfig.Email));
            mailMessage.Subject = "User Code.";
            mailMessage.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = template };
            mailMessage.To.Add(new MailboxAddress("", userEmail));
            try
            {
                await smtpClient.SendAsync(mailMessage);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Sending error: {0}", ex.Message);
                return false;
            }
        }
        public async Task SendEmail(string email, string code)
        {
            await Send("mailtemplate.html", email, code);
        }
    }
}
