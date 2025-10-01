using System.Collections.Generic;
using System.Threading.Tasks;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Repositories.Interfaces
{
    public interface INotificationRepository
    {
        Task AddAsync(Notification notification);
        Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false);
        Task MarkAsReadAsync(int notificationId);
    }
}
