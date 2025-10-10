using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    /// <summary>
    /// خدمة إشعارات تعتمد على جدول Notifications.
    /// تُنشئ إشعار للشركة عند تقديم الطلب،
    /// وتُشعر المستخدم عند تغيير حالة طلبه (UnderReview/Interview/Rejected/Hired).
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly PlatformJobsContext _db;
        private readonly INotificationRepository _notifRepo;
        private readonly ICompanyUserRepository _companyUserRepo;

        // الأدوار المستقبِلة لإشعار "وصل طلب جديد"
        private static readonly HashSet<string> CompanyRecipientRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "Owner"
        };

        public NotificationService(
            PlatformJobsContext db,
            INotificationRepository notifRepo,
            ICompanyUserRepository companyUserRepo)
        {
            _db = db;
            _notifRepo = notifRepo;
            _companyUserRepo = companyUserRepo;
        }

        public async Task NotifyJobAppliedAsync(Order order, int actorUserId)
        {
            var job = await _db.Jobs
                .Where(j => j.JobId == order.JobId)
                .Select(j => new { j.JobId, j.Title, j.CompanyId })
                .FirstOrDefaultAsync();
            if (job is null) return;

            var applicantName = await _db.Users
                .Where(u => u.UserId == order.UserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? $"User #{order.UserId}";

            var recipients = await _companyUserRepo
                .QueryCompanyUsers(job.CompanyId)
                .Where(cu => CompanyRecipientRoles.Contains(cu.Role.RoleName))
                .Select(cu => cu.UserId)
                .Distinct()
                .ToListAsync();
            if (recipients.Count == 0) return;

            var message = $"{applicantName} applied for \"{job.Title}\" (Order #{order.OrderId}).";
            var now = DateTime.UtcNow;

            var rows = recipients.Select(uid => new Notification
            {
                UserId = uid,
                NotificationType = NotificationTypes.JobApplied,
                Message = message,
                IsRead = false,
                SentAt = now,

                // ✅ الحقول الخفيفة
                ActorUserId = order.UserId,
                ActorName = applicantName,
                JobId = job.JobId,
                JobTitle = job.Title,
                OrderId = order.OrderId,
                CompanyId = job.CompanyId
            });

            await _notifRepo.AddRangeAsync(rows);
        }

        /// <summary>
        /// إشعار المتقدّم بتغيير حالة طلبه. لو الحالة "Interview" ونملك موعدًا، تُضاف تفاصيل الموعد للرسالة.
        /// </summary>
        public async Task NotifyApplicationStatusChangedAsync(Order order, string newStatus, int actorUserId)
        {
            var jobTitle = await _db.Jobs
                .Where(j => j.JobId == order.JobId)
                .Select(j => j.Title)
                .FirstOrDefaultAsync() ?? $"Job #{order.JobId}";

            var actorName = await _db.Users
                .Where(u => u.UserId == actorUserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();

            await _notifRepo.AddAsync(new Notification
            {
                UserId = order.UserId,
                NotificationType = ChooseType(newStatus),
                Message = BuildApplicantMessage(jobTitle, newStatus, order.InterviewAt),
                IsRead = false,
                SentAt = DateTime.UtcNow,

                // ✅ الحقول الخفيفة
                ActorUserId = actorUserId,
                ActorName = actorName,
                JobId = order.JobId,
                JobTitle = jobTitle,
                OrderId = order.OrderId,
                CompanyId = order.CompanyId
            });
        }


        public Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false)
            => _notifRepo.GetUserNotificationsAsync(userId, onlyUnread);

        public Task MarkAsReadAsync(int notificationId)
            => _notifRepo.MarkAsReadAsync(notificationId);

        // ===== Helpers =====
        private static string ChooseType(string status) =>
            status switch
            {
                OrderStatuses.Interview => NotificationTypes.InterviewScheduled,
                _ => NotificationTypes.OrderStatusChanged
            };

        private static string BuildApplicantMessage(string jobTitle, string status, DateTimeOffset? interviewAt)
        {
            return status switch
            {
                OrderStatuses.UnderReview =>
                    $"Your application for \"{jobTitle}\" is now under review.",
                OrderStatuses.Interview when interviewAt.HasValue =>
                    $"Interview scheduled for \"{jobTitle}\" on {interviewAt.Value:yyyy-MM-dd HH:mm}.",
                OrderStatuses.Interview =>
                    $"Your application for \"{jobTitle}\" moved to interview stage.",
                OrderStatuses.Rejected =>
                    $"We are sorry. Your application for \"{jobTitle}\" was rejected.",
                OrderStatuses.Hired =>
                    $"Congratulations! You have been hired for \"{jobTitle}\".",
                OrderStatuses.Submitted =>
                    $"Your application for \"{jobTitle}\" has been submitted.",
                _ =>
                    $"Your application for \"{jobTitle}\" status changed to {status}."
            };
        }
    }
}
