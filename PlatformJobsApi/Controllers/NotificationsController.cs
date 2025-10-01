using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _service;
        public NotificationsController(INotificationService service) => _service = service;

        // helper لاستخراج userId من الـJWT
        private int GetCurrentUserId()
        {
            var uid = User.FindFirst("uid")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(uid, out var id) ? id : 0;
        }

        // GET: api/notifications/me?onlyUnread=true
        [HttpGet("me")]
        public async Task<IActionResult> GetMyNotifications([FromQuery] bool onlyUnread = false)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Unauthorized();

            var list = await _service.GetUserNotificationsAsync(userId, onlyUnread);
            return Ok(list);
        }

        // (تبقي على القديمة لو حاب تستخدمها للأدمن)
        // GET: api/notifications/42?onlyUnread=true
        [HttpGet("{userId:int}")]
        [Authorize(Roles = "Admin")] // اختياري: قصر استخدامها على الأدمن فقط
        public async Task<IActionResult> GetUserNotifications(int userId, [FromQuery] bool onlyUnread = false)
        {
            var list = await _service.GetUserNotificationsAsync(userId, onlyUnread);
            return Ok(list);
        }

        // PUT: api/notifications/{id}/read
        [HttpPut("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _service.MarkAsReadAsync(id);
            return NoContent();
        }
    }
}
