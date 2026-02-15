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
    public class ReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(ApplicationDbContext context, ILogger<ReviewsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetSubscriptionReviews(long subscriptionId)
        {
            _logger.LogInformation($"Fetching reviews for subscription ID: {subscriptionId}");
            var reviews = await _context.Reviews
                .Where(r => r.SubscriptionId == subscriptionId)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            
            _logger.LogInformation($"Found {reviews.Count} reviews");
            return Ok(reviews);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> AddReview([FromBody] ReviewRequest request)
        {
            try
            {
                _logger.LogInformation($"Adding review for subscription ID: {request.SubscriptionId}");
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userIdStr)) return Unauthorized();
                long userId = long.Parse(userIdStr);

                var subscription = await _context.Subscriptions.FindAsync(request.SubscriptionId);
                if (subscription == null)
                {
                    return BadRequest(new { message = "Subscription not found" });
                }

                var review = new Review
                {
                    Rating = request.Rating,
                    Comment = request.Comment,
                    FoodImageUrl = request.FoodImageUrl,
                    UserId = userId,
                    SubscriptionId = request.SubscriptionId,
                    CreatedAt = DateTime.Now
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Review added successfully with ID: {review.Id}");
                return Ok(review);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding review");
                return StatusCode(403, new { message = $"Error: {ex.Message}" });
            }
        }
    }
}
