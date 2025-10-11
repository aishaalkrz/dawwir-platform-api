// PlatformJobsApi/Services/Interfaces/IRealtimeNotifier.cs
using System;
using System.Threading.Tasks;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface IRealtimeNotifier
    {
        Task NotifyUnderReview(int userId, int orderId, string? note);
        Task NotifyInterviewScheduled(int userId, int orderId, DateTime interviewAt, string? note);
        Task NotifyRejected(int userId, int orderId, string? note);
        Task NotifyHired(int userId, int companyId, int orderId, int jobId, string? note);

        Task NotifyNewOrderSubmitted(
            int companyId, int orderId, int applicantUserId, string applicantName, int jobId, string jobTitle);
    }
}
