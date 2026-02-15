using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MealMasterAPI.Models
{
    [Table("users")]
    public class User
    {
        [Key]
        public long Id { get; set; }
        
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
        [JsonIgnore]
        public string Password { get; set; } = string.Empty;
        
        [Column(TypeName = "varchar(20)")]
        public UserRole Role { get; set; } = UserRole.User;
        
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
        
        // Navigation properties
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
        public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    }

    public enum UserRole
    {
        User,
        Vendor,
        Admin
    }
}