using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Hubs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;
using System.Globalization;

namespace PlatformJobsApi.Services
{
    /// <summary>
    /// خدمة الإشعارات:
    /// - إشعار الشركة عند تقديم طلب جديد (JobApplied) مع بثّ فوري لمجموعة الشركة.
    /// - إشعار المتقدّم عند تغيير حالة طلبه (UnderReview/Interview/Rejected/Hired) مع بثّ فوري لمجموعة المستخدم.
    /// - إدارة قراءة الإشعارات (MarkAsRead/MarkAllAsRead) مع تحقّق الملكية (WHERE UserId = @userId).
    /// - إمكانيّة جلب إشعارات المستخدم (مع onlyUnread).
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly PlatformJobsContext _db;
        private readonly INotificationRepository _notifRepo;
        private readonly ICompanyUserRepository _companyUserRepo;
        private readonly IHubContext<NotificationsHub> _hub;

        // الأدوار داخل الشركة التي تستقبل إشعار "وصول طلب جديد"
        private static readonly HashSet<string> CompanyRecipientRoles =
            new(StringComparer.OrdinalIgnoreCase) { "Owner" /* أضف HR/Recruiter/Admin/Manager إن أردت */ };

        public NotificationService(
            PlatformJobsContext db,
            INotificationRepository notifRepo,
            ICompanyUserRepository companyUserRepo,
            IHubContext<NotificationsHub> hub)
        {
            _db = db;
            _notifRepo = notifRepo;
            _companyUserRepo = companyUserRepo;
            _hub = hub;
        }

        // =============================== إشعار الشركة عند تقديم طلب ===============================
        public async Task NotifyJobAppliedAsync(Order order, int actorUserId)
        {
            // جلب معلومات الوظيفة
            var job = await _db.Jobs.AsNoTracking()
                .Where(j => j.JobId == order.JobId)
                .Select(j => new { j.JobId, j.Title, j.CompanyId })
                .FirstOrDefaultAsync();

            if (job is null) return;

            // اسم المتقدّم
            var applicantName = await _db.Users.AsNoTracking()
                .Where(u => u.UserId == order.UserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? $"المستخدم #{order.UserId}";

            // المستلمون داخل الشركة بحسب الأدوار المحددة
            var recipients = await _companyUserRepo
                .QueryCompanyUsers(job.CompanyId)
                .Where(cu => CompanyRecipientRoles.Contains(cu.Role.RoleName))
                .Select(cu => cu.UserId)
                .Distinct()
                .ToListAsync();

            // الحمولة التي ستُبثّ (حتى لو ما حفظنا صفوف)
            object payload = new
            {
                companyId = job.CompanyId,
                orderId = order.OrderId,
                applicantUserId = order.UserId,
                applicantName,
                jobId = job.JobId,
                jobTitle = job.Title,
                notifIds = Array.Empty<int>()
            };

            // حفظ إشعارات لكل مستلم (إن وُجدوا)
            if (recipients.Count > 0)
            {
                var now = DateTime.UtcNow;
                var rows = recipients.Select(uid => new Notification
                {
                    UserId = uid,
                    NotificationType = NotificationTypes.JobApplied,
                    Message = $"{applicantName} تقدّم لوظيفة \"{job.Title}\" (طلب #{order.OrderId}).",
                    IsRead = false,
                    SentAt = now,

                    ActorUserId = order.UserId,
                    ActorName = applicantName,

                    JobId = job.JobId,
                    JobTitle = job.Title,
                    OrderId = order.OrderId,
                    CompanyId = job.CompanyId
                }).ToList();

                await _notifRepo.AddRangeAsync(rows);

                payload = new
                {
                    companyId = job.CompanyId,
                    orderId = order.OrderId,
                    applicantUserId = order.UserId,
                    applicantName,
                    jobId = job.JobId,
                    jobTitle = job.Title,
                    notifIds = rows.Select(r => r.NotificationId).ToArray()
                };
            }

            // بثّ فوري لمجموعة الشركة
            await _hub.Clients.Group($"company:{job.CompanyId}")
                .SendAsync("NewOrderSubmitted", payload);
        }

        // =============================== إشعار المتقدم بتغيير حالة طلبه ===============================
        public async Task NotifyApplicationStatusChangedAsync(Order order, string newStatus, int actorUserId)
        {
            var job = await _db.Jobs.AsNoTracking()
                .Where(j => j.JobId == order.JobId)
                .Select(j => new { j.JobId, j.Title, j.CompanyId })
                .FirstOrDefaultAsync();

            var jobTitle = job?.Title ?? $"وظيفة #{order.JobId}";
            var companyId = job?.CompanyId ?? order.CompanyId;

            var companyName = await _db.Companies.AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => c.CompanyName)
                .FirstOrDefaultAsync();
            companyName = string.IsNullOrWhiteSpace(companyName) ? "الشركة" : companyName;

            var message = BuildApplicantMessageAr(companyName, jobTitle, newStatus, order.InterviewAt);

            // حفظ إشعار واحد للمستخدم المتقدّم
            var notif = new Notification
            {
                UserId = order.UserId,
                NotificationType = ChooseType(newStatus),
                Message = message,
                IsRead = false,
                SentAt = DateTime.UtcNow,

                ActorUserId = actorUserId, // منفّذ التغيير (للتدقيق)
                ActorName = companyName,   // يظهر للمتقدّم

                JobId = order.JobId,
                JobTitle = jobTitle,
                OrderId = order.OrderId,
                CompanyId = companyId
            };

            await _notifRepo.AddAsync(notif);

            // بثّ فوري للمستخدم
            var userGroup = $"user:{order.UserId}";
            switch (newStatus)
            {
                case OrderStatuses.UnderReview:
                    await _hub.Clients.Group(userGroup).SendAsync("OrderUnderReview", new
                    {
                        orderId = order.OrderId,
                        note = (string?)null,
                        notifId = notif.NotificationId
                    });
                    break;

                case OrderStatuses.Interview:
                    await _hub.Clients.Group(userGroup).SendAsync("InterviewScheduled", new
                    {
                        orderId = order.OrderId,
                        interviewAt = order.InterviewAt?.UtcDateTime,
                        note = (string?)null,
                        notifId = notif.NotificationId
                    });
                    break;

                case OrderStatuses.Rejected:
                    await _hub.Clients.Group(userGroup).SendAsync("OrderRejected", new
                    {
                        orderId = order.OrderId,
                        note = (string?)null,
                        notifId = notif.NotificationId
                    });
                    break;

                case OrderStatuses.Hired:
                    await _hub.Clients.Group(userGroup).SendAsync("OrderHired", new
                    {
                        orderId = order.OrderId,
                        companyId = companyId,
                        jobId = order.JobId,
                        note = (string?)null,
                        notifId = notif.NotificationId
                    });
                    break;

                default:
                    await _hub.Clients.Group(userGroup).SendAsync("OrderStatusChanged", new
                    {
                        orderId = order.OrderId,
                        status = newStatus,
                        notifId = notif.NotificationId
                    });
                    break;
            }
        }

        // =============================== قراءة وإدارة الإشعارات ===============================
        public Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false)
            => _notifRepo.GetUserNotificationsAsync(userId, onlyUnread);

        /// <summary>
        /// يعلّم إشعارًا واحدًا كمقروء بشرط أن يكون مملوكًا لنفس المستخدم.
        /// يُعيد true إذا تم التعديل، false إذا لم يُعثر عليه أو هو مقروء مسبقًا/لا يخصّ المستخدم.
        /// </summary>
        public async Task<bool> MarkAsReadAsync(int notificationId, int userId)
        {
            // إن كانت لديك دالة في الـ Repo بنفس التوقيع، استعملها بدل EF هنا.
            var affected = await _db.Notifications
                .Where(n => n.NotificationId == notificationId && n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

            return affected > 0;
        }

        /// <summary>
        /// يعلّم جميع إشعارات المستخدم كمقروءة بدفعة واحدة. يعيد عدد الصفوف المعدّلة.
        /// </summary>
        public Task<int> MarkAllAsReadAsync(int userId)
        {
            return _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        }

        // =============================== Helpers ===============================
        private static string ChooseType(string status) =>
            status switch
            {
                OrderStatuses.UnderReview => NotificationTypes.UnderReview,
                OrderStatuses.Interview => NotificationTypes.InterviewScheduled,
                OrderStatuses.Rejected => NotificationTypes.Rejected,
                OrderStatuses.Hired => NotificationTypes.Hired,
                _ => NotificationTypes.OrderStatusChanged
            };

        // رسائل عربية للمتقدّم؛ استعمل "ar" لتنسيق غريغوري عربي (بدل ar-SA الهجري).
        private static string BuildApplicantMessageAr(string companyName, string jobTitle, string status, DateTimeOffset? interviewAt)
        {
            var ar = new CultureInfo("ar"); // أو "ar-EG" حسب تفضيلك
            return status switch
            {
                OrderStatuses.UnderReview =>
                    $"تم تحويل طلبك على وظيفة \"{jobTitle}\" في شركة \"{companyName}\" إلى قيد المراجعة.",

                OrderStatuses.Interview when interviewAt.HasValue =>
                    $"حدّدت شركة \"{companyName}\" موعد مقابلة لوظيفة \"{jobTitle}\" بتاريخ {interviewAt.Value.ToString("yyyy/MM/dd HH:mm", ar)}.",

                OrderStatuses.Interview =>
                    $"تم نقل طلبك على وظيفة \"{jobTitle}\" في شركة \"{companyName}\" إلى مرحلة المقابلة.",

                OrderStatuses.Rejected =>
                    $"نعتذر، لم يتم قبول طلبك لوظيفة \"{jobTitle}\" في شركة \"{companyName}\".",

                OrderStatuses.Hired =>
                    $"مبروك! تم قبولك لوظيفة \"{jobTitle}\" في شركة \"{companyName}\".",

                OrderStatuses.Submitted =>
                    $"تم إرسال طلبك لوظيفة \"{jobTitle}\" في شركة \"{companyName}\" بنجاح.",

                _ =>
                    $"تم تغيير حالة طلبك لوظيفة \"{jobTitle}\" في شركة \"{companyName}\" إلى: {status}."
            };
        }
    }
}
