using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MealMasterAPI.Models
{
    [Table("orders")]
    public class Order
    {
        [Key]
        public long Id { get; set; }
        
        [ForeignKey("User")]
        public long UserId { get; set; }
        
        [ForeignKey("Subscription")]
        public long SubscriptionId { get; set; }
        
        public int Duration { get; set; } // 7, 15, or 30 days
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        
        public string AddressLine { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Pincode { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }
        public string PaymentStatus { get; set; } = "PENDING";
        
        [Column(TypeName = "varchar(20)")]
        public OrderStatus Status { get; set; } = OrderStatus.PENDING;
        
        // Navigation properties
        [JsonIgnore]
        public virtual User User { get; set; } = null!;
        
        [JsonIgnore]
        public virtual Subscription Subscription { get; set; } = null!;
        
        // Computed properties matching Java @Transient methods
        [NotMapped]
        public long GetSubscriptionId => SubscriptionId;
        
        [NotMapped]
        public long GetUserId => UserId;
        
        [NotMapped]
        public long? GetVendorId => Subscription?.VendorId;
        
        [NotMapped]
        public int GetDurationDays => Duration;
        
        [NotMapped]
        public string GetDeliveryAddress => $"{AddressLine}, {City}, {State} - {Pincode}";
        
        [NotMapped]
        public Dictionary<string, string> GetAddress => new()
        {
            ["addressLine"] = AddressLine,
            ["city"] = City,
            ["state"] = State,
            ["pincode"] = Pincode
        };
        
        [NotMapped]
        public DateTime GetCreatedAtUtc => OrderDate;
    }

    public enum OrderStatus
    {
        PENDING,
        CONFIRMED,
        DELIVERED,
        CANCELLED
    }
}