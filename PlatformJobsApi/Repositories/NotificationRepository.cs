using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly PlatformJobsContext _db;
        public NotificationRepository(PlatformJobsContext db) => _db = db;

        public async Task AddAsync(Notification notification)
        {
            _db.Notifications.Add(notification);
            await _db.SaveChangesAsync();
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false)
        {
            IQueryable<Notification> query = _db.Notifications.Where(n => n.UserId == userId);

            if (onlyUnread)
                query = query.Where(n => !n.IsRead);

            query = query.OrderByDescending(n => n.SentAt);

            return await query.ToListAsync();
        }

        public async Task MarkAsReadAsync(int notificationId)
        {
            var n = await _db.Notifications.FindAsync(notificationId);
            if (n == null) return;

            n.IsRead = true;
            await _db.SaveChangesAsync();
        }
    }
}
