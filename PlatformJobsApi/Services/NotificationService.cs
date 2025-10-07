using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class NotificationService : INotificationService
    {
        private readonly PlatformJobsContext _db;
        private readonly INotificationRepository _notifRepo;
        private readonly ICompanyUserRepository _companyUserRepo;

        public NotificationService(
            PlatformJobsContext db,
            INotificationRepository notifRepo,
            ICompanyUserRepository companyUserRepo)
        {
            _db = db;
            _notifRepo = notifRepo;
            _companyUserRepo = companyUserRepo;
        }

        /// <summary>
        /// إشعار الشركة (HR/Owner) عند تقديم المستخدم على وظيفة.
        /// </summary>
        public async Task NotifyJobAppliedAsync(Order order, int actorUserId)
        {
            // نجيب عنوان الوظيفة ومعرّف الشركة
            var job = await _db.Jobs
                .Where(j => j.JobId == order.JobId)
                .Select(j => new { j.JobId, j.Title, j.CompanyId })
                .FirstAsync();

            // نجيب اسم المتقدّم لرسالة ألطف (fallback لو الاسم غير موجود)
            var applicantName = await _db.Users
                .Where(u => u.UserId == order.UserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? $"User #{order.UserId}";

            // كل أعضاء الشركة بدور HR أو Owner
            var recipientUserIds = await _companyUserRepo
                .QueryCompanyUsers(job.CompanyId)
                .Where(cu => cu.Role.RoleName == "HR" || cu.Role.RoleName == "Owner")
                .Select(cu => cu.UserId)
                .ToListAsync();

            if (recipientUserIds.Count == 0) return;

            var message = $"{applicantName} applied for \"{job.Title}\"";

            foreach (var uid in recipientUserIds)
            {
                await _notifRepo.AddAsync(new Notification
                {
                    UserId = uid,                      // المستلم: HR/Owner
                    NotificationType = "JobApplied",
                    Message = message,
                    IsRead = false,
                    SentAt = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// إشعار المتقدّم عند تغيير حالة طلبه (Accepted/Rejected).
        /// </summary>
        public async Task NotifyApplicationStatusChangedAsync(Order order, string newStatus, int actorUserId)
        {
            var jobTitle = await _db.Jobs
                .Where(j => j.JobId == order.JobId)
                .Select(j => j.Title)
                .FirstOrDefaultAsync() ?? $"Job #{order.JobId}";

            var msg = $"Your application for \"{jobTitle}\" has been {newStatus.ToLower()}";

            await _notifRepo.AddAsync(new Notification
            {
                UserId = order.UserId,               // المستلم: المتقدّم
                NotificationType = $"Application{newStatus}", // ApplicationAccepted/Rejected
                Message = msg,
                IsRead = false,
                SentAt = DateTime.UtcNow
            });
        }

        public Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false)
            => _notifRepo.GetUserNotificationsAsync(userId, onlyUnread);

        public Task MarkAsReadAsync(int notificationId)
            => _notifRepo.MarkAsReadAsync(notificationId);
    }
}
