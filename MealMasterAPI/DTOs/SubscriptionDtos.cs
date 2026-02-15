using System.ComponentModel.DataAnnotations;

namespace MealMasterAPI.DTOs
{
    public class SubscriptionRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        public string City { get; set; } = string.Empty;
        
        [Required]
        public string PlanType { get; set; } = string.Empty;
        
        public string? ImageUrl { get; set; }
        
        [Required]
        public double Price7 { get; set; }
        
        [Required]
        public double Price15 { get; set; }
        
        [Required]
        public double Price30 { get; set; }
        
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
    }
}
