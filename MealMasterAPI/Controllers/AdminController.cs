using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MealMasterAPI.Data;
using MealMasterAPI.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace MealMasterAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var users = await _context.Users.ToListAsync();
                return Ok(users);
            }
            catch (Exception)
            {
                return Forbid();
            }
        }

        [HttpGet("subscriptions")]
        public async Task<IActionResult> GetAllSubscriptions()
        {
            try
            {
                var subscriptions = await _context.Subscriptions.Include(s => s.Vendor).ToListAsync();
                return Ok(subscriptions);
            }
            catch (Exception)
            {
                return Forbid();
            }
        }

        [HttpGet("orders")]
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
                return Forbid();
            }
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(long id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null) return NotFound();

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (Exception)
            {
                return Forbid();
            }
        }

        [HttpDelete("subscriptions/{id}")]
        public async Task<IActionResult> DeleteSubscription(long id)
        {
            try
            {
                var subscription = await _context.Subscriptions.FindAsync(id);
                if (subscription == null) return NotFound();

                _context.Subscriptions.Remove(subscription);
                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (Exception)
            {
                return Forbid();
            }
        }
    }
}
