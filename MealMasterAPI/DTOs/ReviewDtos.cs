using System.ComponentModel.DataAnnotations;

namespace MealMasterAPI.DTOs
{
    public class ReviewRequest
    {
        [Required]
        public long SubscriptionId { get; set; }
        
        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }
        
        [Required]
        [MaxLength(1000)]
        public string Comment { get; set; } = string.Empty;
        
        public string? FoodImageUrl { get; set; }
    }
}
