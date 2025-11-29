using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EventManagementSystem.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var email = new MimeMessage();
            email.Sender = MailboxAddress.Parse(_config["MailSettings:Mail"]);
            email.From.Add(new MailboxAddress(_config["MailSettings:DisplayName"], _config["MailSettings:Mail"]));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;

            var builder = new BodyBuilder();
            builder.HtmlBody = body;
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            try
            {
                await smtp.ConnectAsync(_config["MailSettings:Host"], int.Parse(_config["MailSettings:Port"] ?? "587"), SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_config["MailSettings:Mail"], _config["MailSettings:Password"]);
                await smtp.SendAsync(email);
            }
            catch (Exception ex)
            {
                // Ghi log lỗi nếu gửi thất bại (nhưng không làm sập web)
                Console.WriteLine("Lỗi gửi email: " + ex.Message);
            }
            finally
            {
                await smtp.DisconnectAsync(true);
            }
        }
    }
}