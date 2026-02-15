using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MealMasterAPI.Models
{
    [Table("reviews")]
    public class Review
    {
        [Key]
        public long Id { get; set; }
        
        [ForeignKey("User")]
        public long UserId { get; set; }
        
        [ForeignKey("Subscription")]
        public long SubscriptionId { get; set; }
        
        [Range(1, 5)]
        public int Rating { get; set; }
        
        [Required]
        [MaxLength(1000)]
        public string Comment { get; set; } = string.Empty;
        
        public string? FoodImageUrl { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        // Navigation properties
        [JsonIgnore]
        public virtual User User { get; set; } = null!;
        
        [JsonIgnore]
        public virtual Subscription Subscription { get; set; } = null!;
    }
}