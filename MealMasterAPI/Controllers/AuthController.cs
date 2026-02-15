using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MealMasterAPI.Data;
using MealMasterAPI.Models;
using MealMasterAPI.DTOs;
using MealMasterAPI.Services;
using BCrypt.Net;

namespace MealMasterAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly JwtService _jwtService;
        private readonly IOtpService _otpService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            ApplicationDbContext context, 
            JwtService jwtService, 
            IOtpService otpService,
            ILogger<AuthController> logger)
        {
            _context = context;
            _jwtService = jwtService;
            _otpService = otpService;
            _logger = logger;
        }

        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] OtpRequest request)
        {
            try
            {
                _logger.LogInformation($"Received OTP request for email: {request.Email}");

                if (await _context.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                string otp = await _otpService.GenerateOtpAsync(request.Email);
                _logger.LogInformation($"Generated OTP: {otp} for email: {request.Email}");

                return Ok(new { message = "OTP sent successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error sending OTP to {request.Email}");
                return StatusCode(500, new { message = $"Failed to send OTP: {ex.Message}" });
            }
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyRequest request)
        {
            try
            {
                bool isValid = await _otpService.VerifyOtpAsync(request.Email, request.Otp);
                if (isValid)
                {
                    return Ok(new { message = "OTP verified successfully" });
                }
                else
                {
                    return BadRequest(new { message = "Invalid or expired OTP" });
                }
            }
            catch (Exception)
            {
                return BadRequest(new { message = "OTP verification failed" });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Email))
                {
                    return BadRequest(new { message = "Email is required" });
                }
                if (string.IsNullOrWhiteSpace(request.Password))
                {
                    return BadRequest(new { message = "Password is required" });
                }

                _logger.LogInformation($"Attempting login for email: {request.Email.Trim()}");
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == request.Email.Trim());

                if (user == null)
                {
                    _logger.LogWarning($"Login failed: User not found with email {request.Email}");
                    return BadRequest(new { message = "User not found with this email" });
                }

                if (!BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
                {
                    _logger.LogWarning($"Login failed: Invalid password for email {request.Email}");
                    return BadRequest(new { message = "Invalid password" });
                }

                _logger.LogInformation($"Login successful for email: {request.Email}");
                string token = _jwtService.GenerateToken(user);
                
                return Ok(new AuthResponse(
                    token, 
                    user.Id, 
                    user.Name, 
                    user.Email, 
                    user.Role.ToString(), 
                    user.City));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return BadRequest(new { message = $"Login failed: {ex.Message}" });
            }
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            try
            {
                if (await _context.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                var user = new User
                {
                    Name = request.Name,
                    Email = request.Email,
                    Mobile = request.Mobile,
                    Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = Enum.Parse<UserRole>(request.Role, true),
                    AddressLine = request.AddressLine,
                    City = request.City,
                    State = request.State,
                    Pincode = request.Pincode
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                string token = _jwtService.GenerateToken(user);
                return Ok(new AuthResponse(
                    token, 
                    user.Id, 
                    user.Name, 
                    user.Email, 
                    user.Role.ToString(), 
                    user.City));
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}