using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface INotificationRepository
    {
        // إنشاء
        Task AddAsync(Notification notification);
        Task AddRangeAsync(IEnumerable<Notification> notifications);

        // قراءة
        Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false, int? skip = null, int? take = null);
        Task<int> GetUnreadCountAsync(int userId);

        // تحديث
        Task MarkAsReadAsync(int notificationId, int? userId = null); // userId للتحقق من الملكية (اختياري)
        Task MarkAllAsReadAsync(int userId);

        // حذف (اختياري)
        Task<bool> DeleteAsync(int notificationId, int userId);
    }
}
