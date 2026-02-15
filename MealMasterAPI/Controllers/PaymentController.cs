using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MealMasterAPI.Data;
using MealMasterAPI.Models;
using MealMasterAPI.DTOs;
using Razorpay.Api;
using System.Security.Cryptography;
using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF;

namespace MealMasterAPI.Controllers
{
    [ApiController]
    [Route("api")]
    public class PaymentController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly string _razorpayKeyId;
        private readonly string _razorpayKeySecret;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(ApplicationDbContext context, IConfiguration configuration, ILogger<PaymentController> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _razorpayKeyId = _configuration["Razorpay:KeyId"] ?? "";
            _razorpayKeySecret = _configuration["Razorpay:KeySecret"] ?? "";
            
            // Initializing QuestPDF license
            Settings.License = LicenseType.Community;
        }

        [HttpPost("orders/{id}/create-payment")]
        public async Task<IActionResult> CreatePayment(long id)
        {
            _logger.LogInformation($"Processing payment request for order ID: {id}");
            try
            {
                var order = await _context.Orders.FindAsync(id);
                if (order == null)
                {
                    return BadRequest(new { error = "Order not found" });
                }

                RazorpayClient client = new RazorpayClient(_razorpayKeyId, _razorpayKeySecret);

                Dictionary<string, object> options = new Dictionary<string, object>();
                options.Add("amount", (int)(order.Amount * 100)); // amount in the smallest currency unit
                options.Add("receipt", "order_" + order.Id);
                options.Add("currency", "INR");
                
                Razorpay.Api.Order razorpayOrder = client.Order.Create(options);
                string razorpayOrderId = razorpayOrder["id"].ToString();

                order.RazorpayOrderId = razorpayOrderId;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    orderId = razorpayOrderId,
                    amount = razorpayOrder["amount"],
                    currency = razorpayOrder["currency"],
                    keyId = _razorpayKeyId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment creation failed");
                return StatusCode(500, new { error = "Server error: " + ex.Message });
            }
        }

        [HttpPost("orders/{id}/verify-payment")]
        public async Task<IActionResult> VerifyPayment(long id, [FromBody] PaymentRequest paymentRequest)
        {
            try
            {
                var order = await _context.Orders.FindAsync(id);
                if (order == null)
                {
                    return BadRequest(new { error = "Order not found" });
                }

                string generatedSignature = GenerateSignature(
                    paymentRequest.RazorpayOrderId,
                    paymentRequest.RazorpayPaymentId,
                    _razorpayKeySecret);

                if (generatedSignature == paymentRequest.RazorpaySignature)
                {
                    order.RazorpayPaymentId = paymentRequest.RazorpayPaymentId;
                    order.PaymentStatus = "COMPLETED";
                    order.Status = OrderStatus.CONFIRMED;
                    await _context.SaveChangesAsync();

                    return Ok(new
                    {
                        status = "success",
                        message = "Payment verified successfully",
                        orderId = order.Id,
                        paymentId = paymentRequest.RazorpayPaymentId
                    });
                }
                else
                {
                    order.PaymentStatus = "FAILED";
                    await _context.SaveChangesAsync();
                    return BadRequest(new { error = "Payment verification failed" });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Payment verification failed: " + ex.Message });
            }
        }

        private string GenerateSignature(string orderId, string paymentId, string secret)
        {
            string payload = orderId + "|" + paymentId;
            byte[] secretBytes = Encoding.UTF8.GetBytes(secret);
            using (var hmac = new HMACSHA256(secretBytes))
            {
                byte[] hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        [HttpGet("orders/{id}/receipt")]
        public async Task<IActionResult> DownloadReceipt(long id)
        {
            var order = await _context.Orders
                .Include(o => o.Subscription)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            if (order.PaymentStatus != "COMPLETED" && order.Status != OrderStatus.CONFIRMED)
            {
                return BadRequest("Order payment not completed");
            }

            var pdf = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header().AlignCenter().Text("MEALMASTER").SemiBold().FontSize(24).FontColor(Colors.Blue.Medium);

                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(col =>
                    {
                        col.Item().AlignCenter().Text("Official Payment Receipt").FontSize(16).FontColor(Colors.Grey.Medium);
                        col.Spacing(20);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                            });

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Order ID");
                            table.Cell().Padding(5).Text(order.Id.ToString());

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Payment ID");
                            table.Cell().Padding(5).Text(order.RazorpayPaymentId ?? "N/A");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Subscription");
                            table.Cell().Padding(5).Text(order.Subscription?.Name ?? "N/A");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Plan Type");
                            table.Cell().Padding(5).Text(order.Subscription?.PlanType.ToString() ?? "N/A");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Duration");
                            table.Cell().Padding(5).Text($"{order.Duration} Days");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Amount Paid");
                            table.Cell().Padding(5).Text($"INR {order.Amount}");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Order Date");
                            table.Cell().Padding(5).Text(order.OrderDate.ToShortDateString());
                            
                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("Start Date");
                            table.Cell().Padding(5).Text(order.StartDate?.ToShortDateString() ?? "N/A");

                            table.Cell().Padding(5).Background(Colors.Grey.Lighten4).Text("End Date");
                            table.Cell().Padding(5).Text(order.EndDate?.ToShortDateString() ?? "N/A");
                        });

                        col.Spacing(20);
                        col.Item().Text("Delivery Address:").SemiBold();
                        col.Item().Text(order.GetDeliveryAddress);
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Thank you for choosing MealMaster! Visit us again.");
                    });
                });
            }).GeneratePdf();

            return File(pdf, "application/pdf", $"receipt_{order.Id}.pdf");
        }
    }
}
