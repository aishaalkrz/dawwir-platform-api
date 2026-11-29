using PlatformJobsApi.Helpers;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services;

/// <summary>
/// خدمة الإدارة الشاملة - تجمع كل repositories الأدمن
/// </summary>
public class AdminService : IAdminService
{
    private readonly IHttpContextAccessor _http;
    private readonly IAdminDashboardRepository _dashboardRepo;
    private readonly IAdminUserRepository _userRepo;
    private readonly IAdminCompanyRepository _companyRepo;
    private readonly IAdminJobRepository _jobRepo;
    private readonly IAdminOrderRepository _orderRepo;
    private readonly IAdminReviewRepository _reviewRepo;
    private readonly IAdminTimeSeriesRepository _tsRepo;


    public AdminService(
        IAdminDashboardRepository dashboardRepo,
        IAdminUserRepository userRepo,
        IAdminCompanyRepository companyRepo,
        IAdminJobRepository jobRepo,
        IAdminOrderRepository orderRepo,
        IAdminReviewRepository reviewRepo,
        IAdminTimeSeriesRepository tsRepo, IHttpContextAccessor http)
    {
        _http = http;
        _dashboardRepo = dashboardRepo;
        _userRepo = userRepo;
        _companyRepo = companyRepo;
        _jobRepo = jobRepo;
        _orderRepo = orderRepo;
        _reviewRepo = reviewRepo;
        _tsRepo = tsRepo;
    }

    #region Dashboard

    public Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default)
        => _dashboardRepo.GetSummaryAsync(ct);

    #endregion

    #region Users

    public Task<PagedResult<AdminUserListItemDto>> GetUsersAsync(
        AdminUserListRequest req, CancellationToken ct = default)
        => _userRepo.GetUsersAsync(req, ct);

    public Task<AdminUserDetailDto?> GetUserAsync(int userId, CancellationToken ct = default)
        => _userRepo.GetUserAsync(userId, ct);

    public Task<bool> ActivateUserAsync(AdminUserActivateCommand cmd, CancellationToken ct = default)
        => _userRepo.ActivateAsync(cmd.UserId, ct, _http.HttpContext?.User.GetUserId());

    public Task<bool> DeactivateUserAsync(AdminUserDeactivateCommand cmd, CancellationToken ct = default)
        => _userRepo.DeactivateAsync(cmd.UserId, cmd.Reason, ct, _http.HttpContext?.User.GetUserId());

    public Task<bool> HardDeleteUserAsync(AdminUserHardDeleteCommand cmd, CancellationToken ct = default)
        => _userRepo.HardDeleteAsync(cmd.UserId, ct, _http.HttpContext?.User.GetUserId());

    #endregion

    #region Companies

    public Task<PagedResult<AdminCompanyListItemDto>> GetCompaniesAsync(
        AdminCompanyListRequest req, CancellationToken ct = default)
        => _companyRepo.GetCompaniesAsync(req, ct);

    public Task<AdminCompanyDetailDto?> GetCompanyAsync(int companyId, CancellationToken ct = default)
        => _companyRepo.GetCompanyAsync(companyId, ct);

    public Task<bool> SetCompanyStatusAsync(
        AdminCompanySetStatusCommand cmd, CancellationToken ct = default)
        => _companyRepo.SetStatusAsync(cmd.CompanyId, cmd.CompanyStatus, cmd.Reason, ct);

    #endregion

    #region Jobs

    public Task<PagedResult<AdminJobListItemDto>> GetJobsAsync(
        AdminJobListRequest req, CancellationToken ct = default)
        => _jobRepo.GetJobsAsync(req, ct);

    public Task<AdminJobDetailDto?> GetJobAsync(int jobId, int companyId, CancellationToken ct = default)
        => _jobRepo.GetJobAsync(jobId, companyId, ct);

    public Task<bool> SetJobStatusAsync(AdminJobSetStatusCommand cmd, CancellationToken ct = default)
        => _jobRepo.SetStatusAsync(cmd.JobId, cmd.CompanyId, cmd.JobStatus, ct);

    #endregion

    #region Orders

    public Task<PagedResult<AdminOrderListItemDto>> GetOrdersAsync(
        AdminOrderListRequest req, CancellationToken ct = default)
        => _orderRepo.GetOrdersAsync(req, ct);

    public Task<AdminOrderDetailDto?> GetOrderAsync(int orderId, CancellationToken ct = default)
        => _orderRepo.GetOrderAsync(orderId, ct);

    public Task<bool> SetOrderStatusAsync(
        AdminOrderSetStatusCommand cmd, CancellationToken ct = default)
        => _orderRepo.SetStatusAsync(cmd.OrderId, cmd.OrderStatus, ct);

    public Task<bool> ScheduleInterviewAsync(
        AdminOrderScheduleInterviewCommand cmd, CancellationToken ct = default)
        => _orderRepo.ScheduleInterviewAsync(cmd.OrderId, cmd.InterviewAt, cmd.Note, ct);

    public Task<bool> MarkHiredAsync(AdminOrderMarkHiredCommand cmd, CancellationToken ct = default)
        => _orderRepo.MarkHiredAsync(cmd.OrderId, cmd.HiredAt, cmd.HiredForJobId, ct);

    public Task<bool> RejectOrderAsync(AdminOrderRejectCommand cmd, CancellationToken ct = default)
        => _orderRepo.RejectAsync(cmd.OrderId, cmd.Note, ct);

    #endregion

    #region Reviews

    public Task<PagedResult<AdminReviewListItemDto>> GetReviewsAsync(
        AdminReviewListRequest req, CancellationToken ct = default)
        => _reviewRepo.GetReviewsAsync(req, ct);

    public Task<AdminTimeSeriesResponse> GetDashboardTimeSeriesAsync(int days, CancellationToken ct = default)
    => _tsRepo.GetLastNDaysAsync(days, ct);

    public Task<List<AdminTopCompanyDto>> GetTopCompaniesAsync(int top = 5, CancellationToken ct = default)
    {
       return  _dashboardRepo.GetTopCompaniesAsync(top, ct);
    }
    #endregion
}