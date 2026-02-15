using System.ComponentModel.DataAnnotations;

namespace MealMasterAPI.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [RegularExpression(@"^[a-zA-Z\s]{2,50}$", ErrorMessage = "Name must contain only letters and spaces (2-50 characters)")]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [EmailAddress]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address")]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Mobile must be a valid 10-digit Indian number starting with 6-9")]
        public string Mobile { get; set; } = string.Empty;
        
        [Required]
        public string Password { get; set; } = string.Empty;
        
        [Required]
        public string Role { get; set; } = "User";
        
        [Required]
        [RegularExpression(@"^[a-zA-Z0-9\s,.-]{5,100}$", ErrorMessage = "Address must be 5-100 characters with letters, numbers, spaces and basic punctuation")]
        public string AddressLine { get; set; } = string.Empty;
        
        [Required]
        [RegularExpression(@"^[a-zA-Z\s]{2,30}$", ErrorMessage = "City must contain only letters and spaces (2-30 characters)")]
        public string City { get; set; } = string.Empty;
        
        [Required]
        [RegularExpression(@"^[a-zA-Z\s]{2,30}$", ErrorMessage = "State must contain only letters and spaces (2-30 characters)")]
        public string State { get; set; } = string.Empty;
        
        [Required]
        [RegularExpression(@"^[1-9][0-9]{5}$", ErrorMessage = "Pincode must be 6 digits and cannot start with 0")]
        public string Pincode { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;

        public AuthResponse() { }

        public AuthResponse(string token, long id, string name, string email, string role, string city)
        {
            Token = token;
            Id = id;
            Name = name;
            Email = email;
            Role = role;
            City = city;
        }
    }

    public class OtpRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public class OtpVerifyRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        [StringLength(6, MinimumLength = 6)]
        public string Otp { get; set; } = string.Empty;
    }
}