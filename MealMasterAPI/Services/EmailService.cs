using System.Net;
using System.Net.Mail;

namespace MealMasterAPI.Services
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string email, string otp);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOtpEmailAsync(string email, string otp)
        {
            try
            {
                var smtpHost = _configuration["Email:Host"];
                var smtpPort = int.Parse(_configuration["Email:Port"] ?? "587");
                var smtpUsername = _configuration["Email:Username"];
                var smtpPassword = _configuration["Email:Password"];
                var fromEmail = _configuration["Email:From"] ?? smtpUsername;

                using var client = new SmtpClient(smtpHost, smtpPort)
                {
                    Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail!, "MealMaster"),
                    Subject = "MealMaster - Email Verification OTP",
                    Body = $"Your OTP for MealMaster registration is: {otp}\n\nThis OTP will expire in 5 minutes.\n\nIf you didn't request this, please ignore this email.",
                    IsBodyHtml = false
                };

                mailMessage.To.Add(email);
                await client.SendMailAsync(mailMessage);
                
                _logger.LogInformation($"OTP email sent successfully to {email}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send OTP email to {email}");
                throw;
            }
        }
    }
}