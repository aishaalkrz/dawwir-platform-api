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
    /// خدمة إشعارات تعتمد على جدول Notifications.
    /// تُنشئ إشعارًا للشركة عند تقديم الطلب،
    /// وتُشعر المستخدم عند تغيير حالة طلبه (UnderReview/Interview/Rejected/Hired)،
    /// كما تبثّ الإشعارات فوريًا عبر SignalR.
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly PlatformJobsContext _db;
        private readonly INotificationRepository _notifRepo;
        private readonly ICompanyUserRepository _companyUserRepo;
        private readonly IHubContext<NotificationsHub> _hub;

        // الأدوار المستقبِلة لإشعار "وصل طلب جديد"
        private static readonly HashSet<string> CompanyRecipientRoles =
            new(StringComparer.OrdinalIgnoreCase) { "Owner" /* أضف HR/Recruiter إن رغبت */ };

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

        /// <summary>
        /// إشعار الشركة بوصول طلب جديد من مستخدم.
        /// يُحفَظ في الجدول ويُبَثّ إلى مجموعة company:{companyId}.
        /// </summary>
        public async Task NotifyJobAppliedAsync(Order order, int actorUserId)
        {
            var job = await _db.Jobs.AsNoTracking()
                .Where(j => j.JobId == order.JobId)
                .Select(j => new { j.JobId, j.Title, j.CompanyId })
                .FirstOrDefaultAsync();

            if (job is null) return;

            var applicantName = await _db.Users.AsNoTracking()
                .Where(u => u.UserId == order.UserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? $"المستخدم #{order.UserId}";

            // من تُرسل لهم إشعارات الشركة
            var recipients = await _companyUserRepo
                .QueryCompanyUsers(job.CompanyId)
                .Where(cu => CompanyRecipientRoles.Contains(cu.Role.RoleName))
                .Select(cu => cu.UserId)
                .Distinct()
                .ToListAsync();

            if (recipients.Count == 0) return;

            // نص إشعار الشركة
            var message = $"قام {applicantName} بالتقديم على وظيفة \"{job.Title}\" (رقم الطلب {order.OrderId}).";
            var now = DateTime.UtcNow;

            var rows = recipients.Select(uid => new Notification
            {
                UserId = uid,
                NotificationType = NotificationTypes.JobApplied,
                Message = message,
                IsRead = false,
                SentAt = now,

                // حقول إضافية خفيفة
                ActorUserId = order.UserId,   // صاحب الحدث الحقيقي هو المتقدّم
                ActorName = applicantName,
                JobId = job.JobId,
                JobTitle = job.Title,
                OrderId = order.OrderId,
                CompanyId = job.CompanyId
            }).ToList();

            await _notifRepo.AddRangeAsync(rows);

            // بثّ فوري لواجهة مسؤولي الشركة
            var payload = new
            {
                companyId = job.CompanyId,
                orderId = order.OrderId,
                applicantUserId = order.UserId,
                applicantName,
                jobId = job.JobId,
                jobTitle = job.Title,
                notifIds = rows.Select(r => r.NotificationId).ToArray()
            };

            await _hub.Clients.Group($"company:{job.CompanyId}")
                .SendAsync("NewOrderSubmitted", payload);
        }

        /// <summary>
        /// إشعار المتقدّم بتغيير حالة طلبه. لو الحالة "Interview" ونملك موعدًا، تُضاف تفاصيل الموعد.
        /// ثم البثّ إلى مجموعة user:{userId}.
        /// </summary>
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

            var notif = new Notification
            {
                UserId = order.UserId,
                NotificationType = ChooseType(newStatus),
                Message = message,
                IsRead = false,
                SentAt = DateTime.UtcNow,

                ActorUserId = actorUserId, // للاحتفاظ بمن نفّذ الإجراء (للتدقيق)
                ActorName = companyName, // ✅ المهم: يظهر للمتقدّم اسم الشركة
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

        public Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false)
            => _notifRepo.GetUserNotificationsAsync(userId, onlyUnread);

        public Task MarkAsReadAsync(int notificationId)
            => _notifRepo.MarkAsReadAsync(notificationId);

        // ===== Helpers =====
        private static string ChooseType(string status) =>
            status switch
            {
                OrderStatuses.UnderReview => NotificationTypes.UnderReview,
                OrderStatuses.Interview => NotificationTypes.InterviewScheduled,
                OrderStatuses.Rejected => NotificationTypes.Rejected,
                OrderStatuses.Hired => NotificationTypes.Hired,
                _ => NotificationTypes.OrderStatusChanged
            };

        // الرسائل العربية للمستخدم (تظهر اسم الشركة)
        private static string BuildApplicantMessageAr(string companyName, string jobTitle, string status, DateTimeOffset? interviewAt)
        {
            var ar = new CultureInfo("ar-SA"); // تنسيق عربي/هجري-سعودي أو استخدم "ar" إن أردت عامّة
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
