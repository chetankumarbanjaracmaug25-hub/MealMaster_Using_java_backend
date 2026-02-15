using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MealMasterAPI.Models
{
    [Table("otp_verification")]
    public class OtpVerification
    {
        [Key]
        public long Id { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string Otp { get; set; } = string.Empty;
        
        public DateTime ExpiryTime { get; set; }
        
        public bool Verified { get; set; } = false;
    }
}
