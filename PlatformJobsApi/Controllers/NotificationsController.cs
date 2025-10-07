using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.Models;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notifications;

        public NotificationsController(INotificationService notifications)
        {
            _notifications = notifications;
        }

        // استخراج userId من الـ JWT
        private int CurrentUserId =>
            int.TryParse(User.FindFirst("sub")?.Value ?? User.FindFirst("user_id")?.Value, out var id) ? id : 0;

        // ================== عرض الإشعارات ==================

        /// <summary>
        /// جلب جميع الإشعارات الخاصة بالمستخدم الحالي.
        /// يمكن تمرير ?onlyUnread=true لجلب الغير مقروءة فقط.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<Notification>>> GetMyNotifications([FromQuery] bool onlyUnread = false)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var result = await _notifications.GetUserNotificationsAsync(CurrentUserId, onlyUnread);
            return Ok(result.OrderByDescending(n => n.SentAt));
        }

        /// <summary>
        /// جلب إشعار محدّد بالتعرّف عليه (مثلاً عند الضغط عليه من الواجهة).
        /// </summary>
        [HttpGet("{notificationId:int}")]
        public async Task<ActionResult<Notification>> GetById(int notificationId)
        {
            if (CurrentUserId == 0) return Unauthorized();
            var notifs = await _notifications.GetUserNotificationsAsync(CurrentUserId);
            var notif = notifs.FirstOrDefault(n => n.NotificationId == notificationId);
            if (notif == null) return NotFound();
            return Ok(notif);
        }

        // ================== تحديث حالة القراءة ==================

        /// <summary>
        /// تعيين إشعار كمقروء.
        /// </summary>
        [HttpPut("{notificationId:int}/read")]
        public async Task<IActionResult> MarkAsRead(int notificationId)
        {
            if (CurrentUserId == 0) return Unauthorized();
            await _notifications.MarkAsReadAsync(notificationId);
            return NoContent();
        }

        /// <summary>
        /// تعيين كل الإشعارات كمقروءة دفعة واحدة.
        /// </summary>
        [HttpPut("mark-all-read")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            if (CurrentUserId == 0) return Unauthorized();
            var all = await _notifications.GetUserNotificationsAsync(CurrentUserId, onlyUnread: true);
            foreach (var n in all)
                await _notifications.MarkAsReadAsync(n.NotificationId);
            return NoContent();
        }
    }
}
