using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MealMasterAPI.Models
{
    [Table("subscriptions")]
    public class Subscription
    {
        [Key]
        public long Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        public string City { get; set; } = string.Empty;
        
        [Column(TypeName = "varchar(20)")]
        public PlanType PlanType { get; set; } = PlanType.Veg;
        
        public string? ImageUrl { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price7 { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price15 { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price30 { get; set; }
        
        [Required]
        public string Day1 { get; set; } = string.Empty;
        
        [Required]
        public string Day2 { get; set; } = string.Empty;
        
        [Required]
        public string Day3 { get; set; } = string.Empty;
        
        [Required]
        public string Day4 { get; set; } = string.Empty;
        
        [Required]
        public string Day5 { get; set; } = string.Empty;
        
        [Required]
        public string Day6 { get; set; } = string.Empty;
        
        [Required]
        public string Day7 { get; set; } = string.Empty;
        
        [ForeignKey("Vendor")]
        public long VendorId { get; set; }
        
        // Navigation properties
        [JsonIgnore]
        public virtual User Vendor { get; set; } = null!;
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
        
        [NotMapped]
        public long? GetVendorId => VendorId;
    }

    public enum PlanType
    {
        Veg,
        NonVeg,
        Mix
    }
}