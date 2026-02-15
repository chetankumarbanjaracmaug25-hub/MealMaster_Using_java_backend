using System.ComponentModel.DataAnnotations;

namespace MealMasterAPI.DTOs
{
    public class OrderRequest
    {
        [Required]
        public long SubscriptionId { get; set; }
        
        [Required]
        public int DurationDays { get; set; }
        
        public string? StartDate { get; set; }
        
        [Required]
        public string AddressLine { get; set; } = string.Empty;
        
        [Required]
        public string City { get; set; } = string.Empty;
        
        [Required]
        public string State { get; set; } = string.Empty;
        
        [Required]
        public string Pincode { get; set; } = string.Empty;
        
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public double? Price { get; set; }
    }

    public class PaymentRequest
    {
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
    }
}
