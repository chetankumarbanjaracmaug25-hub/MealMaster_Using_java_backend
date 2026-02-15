using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MealMasterAPI.Data;
using MealMasterAPI.Models;
using MealMasterAPI.DTOs;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace MealMasterAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(ApplicationDbContext context, ILogger<OrdersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request)
        {
            try
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr)) return Unauthorized();
                long userId = long.Parse(userIdStr);

                var subscription = await _context.Subscriptions
                    .FirstOrDefaultAsync(s => s.Id == request.SubscriptionId);

                if (subscription == null)
                {
                    return BadRequest(new { message = "Subscription not found" });
                }

                decimal price;
                if (request.DurationDays == 7) price = subscription.Price7;
                else if (request.DurationDays == 15) price = subscription.Price15;
                else if (request.DurationDays == 30) price = subscription.Price30;
                else return BadRequest(new { message = "Invalid duration. Must be 7, 15, or 30 days." });

                _logger.LogInformation($"Processing order for user ID: {userId}");

                var order = new Order
                {
                    UserId = userId,
                    SubscriptionId = request.SubscriptionId,
                    Duration = request.DurationDays,
                    Amount = price,
                    OrderDate = DateTime.Now,
                    Status = OrderStatus.PENDING,
                    AddressLine = request.AddressLine,
                    City = request.City,
                    State = request.State,
                    Pincode = request.Pincode,
                    Latitude = request.Latitude,
                    Longitude = request.Longitude
                };

                if (!string.IsNullOrEmpty(request.StartDate))
                {
                    if (DateTime.TryParse(request.StartDate, out var start))
                    {
                        order.StartDate = start;
                        order.EndDate = start.AddDays(request.DurationDays);
                    }
                    else
                    {
                        order.StartDate = DateTime.Now;
                        order.EndDate = DateTime.Now.AddDays(request.DurationDays);
                    }
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                return Ok(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return StatusCode(500, new { message = $"Error creating order: {ex.Message}" });
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAllOrders()
        {
            try
            {
                var orders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.Subscription)
                    .ToListAsync();
                return Ok(orders);
            }
            catch (Exception)
            {
                return Unauthorized();
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyOrders()
        {
            try
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr)) return Unauthorized("No token provided");
                long userId = long.Parse(userIdStr);

                var orders = await _context.Orders
                    .Where(o => o.UserId == userId)
                    .Include(o => o.Subscription)
                    .ToListAsync();

                _logger.LogInformation($"Found {orders.Count} orders for user ID: {userId}");
                return Ok(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user orders");
                return StatusCode(500, new { message = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("vendor")]
        [Authorize]
        public async Task<IActionResult> GetVendorOrders()
        {
            try
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr)) return Unauthorized();
                long vendorId = long.Parse(userIdStr);

                var orders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.Subscription)
                    .Where(o => o.Subscription.VendorId == vendorId)
                    .ToListAsync();

                _logger.LogInformation($"Vendor ID: {vendorId} fetched {orders.Count} orders.");
                return Ok(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching vendor orders");
                return Unauthorized();
            }
        }
    }
}