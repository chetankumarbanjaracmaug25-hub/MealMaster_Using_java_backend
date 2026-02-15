using Microsoft.EntityFrameworkCore;
using MealMasterAPI.Data;
using MealMasterAPI.Models;

namespace MealMasterAPI.Services
{
    public interface IOtpService
    {
        Task<string> GenerateOtpAsync(string email);
        Task<bool> VerifyOtpAsync(string email, string otp);
    }

    public class OtpService : IOtpService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<OtpService> _logger;

        public OtpService(ApplicationDbContext context, IEmailService emailService, ILogger<OtpService> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<string> GenerateOtpAsync(string email)
        {
            // Generate 6-digit OTP
            var random = new Random();
            var otp = random.Next(100000, 999999).ToString("D6");

            // Remove any existing OTP for this email
            var existingOtps = await _context.OtpVerifications
                .Where(o => o.Email == email)
                .ToListAsync();
            
            if (existingOtps.Any())
            {
                _context.OtpVerifications.RemoveRange(existingOtps);
            }

            // Create new OTP record
            var otpVerification = new OtpVerification
            {
                Email = email,
                Otp = otp,
                ExpiryTime = DateTime.Now.AddMinutes(5), // 5 minutes expiry to match Java
                Verified = false
            };

            _context.OtpVerifications.Add(otpVerification);
            await _context.SaveChangesAsync();

            // Send OTP via email
            try
            {
                await _emailService.SendOtpEmailAsync(email, otp);
                _logger.LogInformation($"OTP sent successfully to {email}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send OTP email to {email}");
                // In Java, it logs to console as fallback but throws.
                // We'll throw to match Java's behavior if it's critical.
                throw new Exception("Failed to send OTP email", ex);
            }

            return otp;
        }

        public async Task<bool> VerifyOtpAsync(string email, string otp)
        {
            var otpVerification = await _context.OtpVerifications
                .Where(o => o.Email == email && o.Otp == otp && !o.Verified)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync();

            if (otpVerification == null)
            {
                return false;
            }

            if (DateTime.Now > otpVerification.ExpiryTime)
            {
                return false;
            }

            // Mark as verified
            otpVerification.Verified = true;
            await _context.SaveChangesAsync();

            return true;
        }
    }
}