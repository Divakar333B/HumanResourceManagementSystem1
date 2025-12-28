using System.Net;
using System.Net.Mail;

namespace HR_API.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;
        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        // Method for sending OTP (Plain Text is fine here)
        public async Task SendOtpToEmail(string email, string otp)
        {
            var settings = _config.GetSection("EmailSettings");

            var fromEmail = settings["FromEmail"];
            var fromName = settings["FromName"];
            var smtpHost = settings["SmtpHost"];
            var smtpPort = int.Parse(settings["SmtpPort"] ?? "587");
            var username = settings["Username"];
            var password = settings["Password"];
            var enableSsl = bool.Parse(settings["UseSsl"] ?? "true");

            var msg = new MailMessage();
            msg.From = new MailAddress(fromEmail, fromName);
            msg.To.Add(email);
            msg.Subject = "Your OTP Code";
            msg.Body = $"Your OTP is: {otp}\n\nThis OTP is valid for 5 minutes.";

            // Keep false for OTP as it is just simple text
            msg.IsBodyHtml = false;

            using (var smtp = new SmtpClient(smtpHost, smtpPort))
            {
                smtp.Credentials = new NetworkCredential(username, password);
                smtp.EnableSsl = enableSsl;
                await smtp.SendMailAsync(msg);
            }
        }

        // Method for sending General Emails (Offer Letters, Rejections)
        public async Task SendEmailAsync(string to, string subject, string body)
        {
            var settings = _config.GetSection("EmailSettings");
            var fromEmail = settings["FromEmail"];
            var smtpHost = settings["SmtpHost"];
            var smtpPort = int.Parse(settings["SmtpPort"] ?? "587");
            var username = settings["Username"];
            var password = settings["Password"];
            var enableSsl = bool.Parse(settings["UseSsl"] ?? "true");

            using var smtp = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = enableSsl
            };

            var mail = new MailMessage(fromEmail, to, subject, body);

           
            mail.IsBodyHtml = true;

            await smtp.SendMailAsync(mail);
        }
    }
}
