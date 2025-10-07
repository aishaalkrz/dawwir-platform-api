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

        // إنشاء
        public async Task AddAsync(Notification notification)
        {
            _db.Notifications.Add(notification);
            await _db.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<Notification> notifications)
        {
            _db.Notifications.AddRange(notifications);
            await _db.SaveChangesAsync();
        }

        // قراءة
        public async Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false, int? skip = null, int? take = null)
        {
            var q = _db.Notifications
                        .AsNoTracking()
                        .Where(n => n.UserId == userId);

            if (onlyUnread) q = q.Where(n => !n.IsRead);

            q = q.OrderByDescending(n => n.SentAt);

            if (skip.HasValue) q = q.Skip(skip.Value);
            if (take.HasValue) q = q.Take(take.Value);

            return await q.ToListAsync();
        }

        public Task<int> GetUnreadCountAsync(int userId) =>
            _db.Notifications.AsNoTracking()
               .Where(n => n.UserId == userId && !n.IsRead)
               .CountAsync();

        // تحديث
        public async Task MarkAsReadAsync(int notificationId, int? userId = null)
        {
            var q = _db.Notifications.Where(n => n.NotificationId == notificationId);
            if (userId.HasValue) q = q.Where(n => n.UserId == userId.Value);

            var nrow = await q.FirstOrDefaultAsync();
            if (nrow == null) return;

            nrow.IsRead = true;
            await _db.SaveChangesAsync();
        }

        public async Task MarkAllAsReadAsync(int userId)
        {
            // تحديث bulk سريع
            await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
        }

        // حذف (اختياري)
        public async Task<bool> DeleteAsync(int notificationId, int userId)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId);
            if (n == null) return false;
            _db.Notifications.Remove(n);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
