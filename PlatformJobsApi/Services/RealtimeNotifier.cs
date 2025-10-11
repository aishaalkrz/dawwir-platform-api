// PlatformJobsApi/Services/Realtime/RealtimeNotifier.cs
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Hubs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services.Realtime
{
    public class RealtimeNotifier : IRealtimeNotifier
    {
        private readonly IHubContext<NotificationsHub> _hub;
        private readonly INotificationRepository _notifs;
        private readonly ICompanyUserRepository _companyUsers;
        private static readonly HashSet<string> CompanyRecipientRoles =
            new(StringComparer.OrdinalIgnoreCase) { "Owner" };

        public RealtimeNotifier(
            IHubContext<NotificationsHub> hub,
            INotificationRepository notifs,
            ICompanyUserRepository companyUsers)
        {
            _hub = hub;
            _notifs = notifs;
            _companyUsers = companyUsers;
        }

        public async Task NotifyUnderReview(int userId, int orderId, string? note)
        {
            var notif = new Notification
            {
                UserId = userId,
                NotificationType = NotificationTypes.OrderStatusChanged,
                Message = string.IsNullOrWhiteSpace(note)
                    ? "طلبك الآن قيد المراجعة."
                    : note!,
                IsRead = false,
                SentAt = DateTime.UtcNow,
                OrderId = orderId
            };
            await _notifs.AddAsync(notif);

            await _hub.Clients.Group($"user:{userId}")
                .SendAsync("OrderUnderReview", new { orderId, note, notifId = notif.NotificationId });
        }

        public async Task NotifyInterviewScheduled(int userId, int orderId, DateTime interviewAt, string? note)
        {
            var body = $"تم تحديد مقابلة بتاريخ {interviewAt:yyyy/MM/dd HH:mm}."
                       + (string.IsNullOrWhiteSpace(note) ? "" : $" ملاحظة: {note}");
            var notif = new Notification
            {
                UserId = userId,
                NotificationType = NotificationTypes.InterviewScheduled,
                Message = body,
                IsRead = false,
                SentAt = DateTime.UtcNow,
                OrderId = orderId
            };
            await _notifs.AddAsync(notif);

            await _hub.Clients.Group($"user:{userId}")
                .SendAsync("InterviewScheduled", new
                {
                    orderId,
                    interviewAt,
                    note,
                    notifId = notif.NotificationId
                });
        }

        public async Task NotifyRejected(int userId, int orderId, string? note)
        {
            var notif = new Notification
            {
                UserId = userId,
                NotificationType = NotificationTypes.OrderStatusChanged,
                Message = string.IsNullOrWhiteSpace(note)
                    ? "نعتذر، لم يتم قبول الطلب."
                    : note!,
                IsRead = false,
                SentAt = DateTime.UtcNow,
                OrderId = orderId
            };
            await _notifs.AddAsync(notif);

            await _hub.Clients.Group($"user:{userId}")
                .SendAsync("OrderRejected", new { orderId, note, notifId = notif.NotificationId });
        }

        public async Task NotifyHired(int userId, int companyId, int orderId, int jobId, string? note)
        {
            var notif = new Notification
            {
                UserId = userId,
                NotificationType = NotificationTypes.OrderStatusChanged,
                Message = string.IsNullOrWhiteSpace(note)
                    ? "مبروك! تم توظيفك."
                    : note!,
                IsRead = false,
                SentAt = DateTime.UtcNow,
                OrderId = orderId,
                CompanyId = companyId,
                JobId = jobId
            };
            await _notifs.AddAsync(notif);

            await _hub.Clients.Group($"user:{userId}")
                .SendAsync("OrderHired", new
                {
                    orderId,
                    companyId,
                    jobId,
                    note,
                    notifId = notif.NotificationId
                });
        }

        public async Task NotifyNewOrderSubmitted(
            int companyId, int orderId, int applicantUserId, string applicantName, int jobId, string jobTitle)
        {
            // أرسل الإشعار لكل من له دور Owner بالشركة
            var recipients = await _companyUsers.QueryCompanyUsers(companyId)
                .Where(cu => CompanyRecipientRoles.Contains(cu.Role.RoleName))
                .Select(cu => cu.UserId)
                .Distinct()
                .ToListAsync();

            if (recipients.Count == 0)
            {
                // ما في مستقبلين—بس ابثّ للشركة لو واجهتك حاجة للعرض الفوري
                await _hub.Clients.Group($"company:{companyId}").SendAsync("NewOrderSubmitted", new
                {
                    companyId,
                    orderId,
                    applicantUserId,
                    applicantName,
                    jobId,
                    jobTitle,
                    notifId = 0
                });
                return;
            }

            var now = DateTime.UtcNow;
            var notifs = recipients.Select(uid => new Notification
            {
                UserId = uid,
                NotificationType = NotificationTypes.JobApplied,
                Message = $"{applicantName} تقدّم لوظيفة \"{jobTitle}\" (طلب #{orderId}).",
                IsRead = false,
                SentAt = now,
                ActorUserId = applicantUserId,
                ActorName = applicantName,
                JobId = jobId,
                JobTitle = jobTitle,
                OrderId = orderId,
                CompanyId = companyId
            }).ToList();

            await _notifs.AddRangeAsync(notifs);

            await _hub.Clients.Group($"company:{companyId}")
                .SendAsync("NewOrderSubmitted", new
                {
                    companyId,
                    orderId,
                    applicantUserId,
                    applicantName,
                    jobId,
                    jobTitle,
                    notifIds = notifs.Select(n => n.NotificationId).ToArray()
                });
        }
    }
}
