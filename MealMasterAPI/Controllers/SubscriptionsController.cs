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
    public class SubscriptionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<SubscriptionsController> _logger;

        public SubscriptionsController(ApplicationDbContext context, ILogger<SubscriptionsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("mine")]
        [Authorize]
        public async Task<IActionResult> GetMySubscriptions()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized("No valid user ID found in token");
                }

                var subscriptions = await _context.Subscriptions
                    .Where(s => s.VendorId == long.Parse(userId))
                    .ToListAsync();

                _logger.LogInformation($"Found {subscriptions.Count} subscriptions for vendor ID: {userId}");
                return Ok(subscriptions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user subscriptions");
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllSubscriptions([FromQuery] string? city, [FromQuery] string? planType)
        {
            var query = _context.Subscriptions.Include(s => s.Vendor).AsQueryable();

            if (!string.IsNullOrEmpty(city))
            {
                query = query.Where(s => s.City.ToLower() == city.ToLower());
            }

            if (!string.IsNullOrEmpty(planType))
            {
                string normalizedPlanType = planType.Replace("-", "");
                if (Enum.TryParse<PlanType>(normalizedPlanType, true, out var planTypeEnum))
                {
                    query = query.Where(s => s.PlanType == planTypeEnum);
                }
            }

            var subscriptions = await query.ToListAsync();
            return Ok(subscriptions);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetSubscription(long id)
        {
            var subscription = await _context.Subscriptions
                .Include(s => s.Vendor)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (subscription == null)
            {
                return NotFound();
            }

            return Ok(subscription);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateSubscription([FromBody] SubscriptionRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var subscription = new Subscription
            {
                Name = request.Name,
                Description = request.Description,
                City = request.City,
                PlanType = Enum.Parse<PlanType>(request.PlanType.Replace("-", ""), true),
                ImageUrl = request.ImageUrl,
                Price7 = (decimal)request.Price7,
                Price15 = (decimal)request.Price15,
                Price30 = (decimal)request.Price30,
                Day1 = request.Day1,
                Day2 = request.Day2,
                Day3 = request.Day3,
                Day4 = request.Day4,
                Day5 = request.Day5,
                Day6 = request.Day6,
                Day7 = request.Day7,
                VendorId = long.Parse(userId)
            };

            _context.Subscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            return Ok(subscription);
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateSubscription(long id, [FromBody] SubscriptionRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var subscription = await _context.Subscriptions.FindAsync(id);
            if (subscription == null)
            {
                return NotFound();
            }

            if (subscription.VendorId != long.Parse(userId))
            {
                return Forbid();
            }

            subscription.Name = request.Name;
            subscription.Description = request.Description;
            subscription.City = request.City;
            subscription.PlanType = Enum.Parse<PlanType>(request.PlanType.Replace("-", ""), true);
            subscription.ImageUrl = request.ImageUrl;
            subscription.Price7 = (decimal)request.Price7;
            subscription.Price15 = (decimal)request.Price15;
            subscription.Price30 = (decimal)request.Price30;
            subscription.Day1 = request.Day1;
            subscription.Day2 = request.Day2;
            subscription.Day3 = request.Day3;
            subscription.Day4 = request.Day4;
            subscription.Day5 = request.Day5;
            subscription.Day6 = request.Day6;
            subscription.Day7 = request.Day7;

            await _context.SaveChangesAsync();
            return Ok(subscription);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteSubscription(long id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var subscription = await _context.Subscriptions.FindAsync(id);
            if (subscription == null)
            {
                return NotFound();
            }

            if (subscription.VendorId != long.Parse(userId))
            {
                return Forbid();
            }

            _context.Subscriptions.Remove(subscription);
            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}