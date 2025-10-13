using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Admin;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class AdminDashboardRepository : IAdminDashboardRepository
    {
        private readonly PlatformJobsContext _db;

        public AdminDashboardRepository(PlatformJobsContext db)
        {
            _db = db;
        }

        public async Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
        {
            var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);

            // =========================
            // Users aggregate
            // =========================
            var usersAgg = await _db.Users.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Active = g.Count(u => u.IsActive),
                    Suspended = g.Count(u => !u.IsActive)
                })
                .FirstOrDefaultAsync(ct)
                ?? new { Total = 0, Active = 0, Suspended = 0 };

            // =========================
            // Companies aggregate
            // =========================
            var companiesAgg = await _db.Companies.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Approved = g.Count(c => c.CompanyStatus == "Approved"),
                    Pending = g.Count(c => c.CompanyStatus == "Pending"),
                    Suspended = g.Count(c => c.CompanyStatus == "Suspended")
                })
                .FirstOrDefaultAsync(ct)
                ?? new { Total = 0, Approved = 0, Pending = 0, Suspended = 0 };

            // =========================
            // Jobs aggregate
            // =========================
            var jobsAgg = await _db.Jobs.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Open = g.Count(j => j.JobStatus == "open"),
                    Closed = g.Count(j => j.JobStatus == "closed" || j.JobStatus == "filled")
                })
                .FirstOrDefaultAsync(ct)
                ?? new { Total = 0, Open = 0, Closed = 0 };

            // =========================
            // Orders aggregate
            // =========================
            var ordersAgg = await _db.Orders.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Hired = g.Count(o => o.OrderStatus == "hired"),
                    Rejected = g.Count(o => o.OrderStatus == "rejected"),
                    NewLast7 = g.Count(o => o.SubmittedAt >= sevenDaysAgo)
                })
                .FirstOrDefaultAsync(ct)
                ?? new { Total = 0, Hired = 0, Rejected = 0, NewLast7 = 0 };

            // =========================
            // Roles breakdown (owners = Company:Owner ∪ System:Company)
            // =========================
            string SYS = "SYSTEM";
            string COM = "COMPANY";
            string ADMIN = "ADMIN";
            string OWNER = "OWNER";
            string USER = "USER";

            // System:Admin
            var adminIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null
                             && ur.Role.RoleScope != null
                             && ur.Role.RoleName != null
                             && ur.Role.RoleScope.Trim().ToUpper() == SYS
                             && ur.Role.RoleName.Trim().ToUpper() == ADMIN)
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(ct);

            // Company:Owner (قبول اختلافات الاسم الشائعة)
            var companyOwnerIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null
                             && ur.Role.RoleScope != null
                             && ur.Role.RoleName != null
                             && ur.Role.RoleScope.Trim().ToUpper() == COM
                             && (
                                  ur.Role.RoleName.Trim().ToUpper() == OWNER
                               || ur.Role.RoleName.Trim().ToUpper() == "COMPANYOWNER"
                               || ur.Role.RoleName.Trim().ToUpper() == "COMPANY_OWNER"
                               || ur.Role.RoleName.Trim().ToUpper().Contains(OWNER)
                                ))
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(ct);

            // System:Company (نعتبره مالك شركة)
            var systemCompanyIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null
                             && ur.Role.RoleScope != null
                             && ur.Role.RoleName != null
                             && ur.Role.RoleScope.Trim().ToUpper() == SYS
                             && ur.Role.RoleName.Trim().ToUpper() == COM)
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(ct);

            // Company:* (كل أدوار الشركة ما عدا المالك)
            var employeeIdsAll = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null
                             && ur.Role.RoleScope != null
                             && ur.Role.RoleName != null
                             && ur.Role.RoleScope.Trim().ToUpper() == COM
                             && !(
                                  ur.Role.RoleName.Trim().ToUpper() == OWNER
                               || ur.Role.RoleName.Trim().ToUpper() == "COMPANYOWNER"
                               || ur.Role.RoleName.Trim().ToUpper() == "COMPANY_OWNER"
                               || ur.Role.RoleName.Trim().ToUpper().Contains(OWNER)
                                ))
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(ct);

            // System:User (فقط)
            var systemUserIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null
                             && ur.Role.RoleScope != null
                             && ur.Role.RoleName != null
                             && ur.Role.RoleScope.Trim().ToUpper() == SYS
                             && ur.Role.RoleName.Trim().ToUpper() == USER)
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync(ct);

            // ===== فكّ التداخل بالأولوية: Admin > Owner > Employees > User =====
            var adminsSet = adminIds.ToHashSet();
            var ownersSet = companyOwnerIds.Concat(systemCompanyIds)
                                 .Where(id => !adminsSet.Contains(id))
                                 .ToHashSet();
            var employeesSet = employeeIdsAll
                                 .Where(id => !adminsSet.Contains(id) && !ownersSet.Contains(id))
                                 .ToHashSet();
            var usersSet = systemUserIds
                                 .Where(id => !adminsSet.Contains(id) && !ownersSet.Contains(id) && !employeesSet.Contains(id))
                                 .ToHashSet();

            var breakdown = new RolesBreakdownDto
            {
                SystemAdmins = adminsSet.Count,
                CompanyOwners = ownersSet.Count,
                CompanyEmployees = employeesSet.Count,
                SystemUsers = usersSet.Count
            };

            // =========================
            // Build & return DTO
            // =========================
            var dto = new AdminDashboardSummaryDto(
                TotalUsers: usersAgg.Total,
                ActiveUsers: usersAgg.Active,
                SuspendedUsers: usersAgg.Suspended,
                TotalCompanies: companiesAgg.Total,
                ApprovedCompanies: companiesAgg.Approved,
                PendingCompanies: companiesAgg.Pending,
                SuspendedCompanies: companiesAgg.Suspended,
                TotalJobs: jobsAgg.Total,
                OpenJobs: jobsAgg.Open,
                ClosedJobs: jobsAgg.Closed,
                TotalOrders: ordersAgg.Total,
                HiredCount: ordersAgg.Hired,
                RejectedCount: ordersAgg.Rejected,
                NewOrdersLast7Days: ordersAgg.NewLast7
            );

            // لا نغيّر الـ DTO: الخاصية موجودة لديك camelCase
            dto.rolesBreakdown = breakdown;

            return dto;
        }
    

    public async Task<List<AdminTopCompanyDto>> GetTopCompaniesAsync(int top = 5, CancellationToken ct = default)
        {
            var OWNER = "OWNER";
            var COM = "COMPANY";
            var OPEN = "open";

            // مالكون لكل شركة
            var ownersPerCompany = await _db.CompanyUsers.AsNoTracking()
                .Where(cu => cu.Role != null &&
                             cu.Role.RoleScope != null &&
                             cu.Role.RoleName != null &&
                             cu.Role.RoleScope.ToUpper() == COM &&
                             cu.Role.RoleName.ToUpper() == OWNER)
                .GroupBy(cu => cu.CompanyId)
                .Select(g => new {
                    CompanyId = g.Key,
                    Owners = g.Select(x => x.User!.FullName).Distinct().ToList()
                })
                .ToListAsync(ct);

            var ownersMap = ownersPerCompany.ToDictionary(x => x.CompanyId, x => x.Owners);

            // موظفون (أدوار الشركة ما عدا Owner)
            var employeesCount = await _db.CompanyUsers.AsNoTracking()
                .Where(cu => cu.Role != null &&
                             cu.Role.RoleScope != null &&
                             cu.Role.RoleName != null &&
                             cu.Role.RoleScope.ToUpper() == COM &&
                             cu.Role.RoleName.ToUpper() != OWNER)
                .GroupBy(cu => cu.CompanyId)
                .Select(g => new { CompanyId = g.Key, Count = g.Select(x => x.UserId).Distinct().Count() })
                .ToListAsync(ct);

            var empMap = employeesCount.ToDictionary(x => x.CompanyId, x => x.Count);

            // وظائف مفتوحة لكل شركة
            var openJobs = await _db.Jobs.AsNoTracking()
                .Where(j => j.JobStatus == OPEN)
                .GroupBy(j => j.CompanyId)
                .Select(g => new { CompanyId = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            var jobsMap = openJobs.ToDictionary(x => x.CompanyId, x => x.Count);

            // جميع الشركات المرشّحة مع الأرقام
            var baseQuery = await _db.Companies.AsNoTracking()
                .Select(c => new {
                    c.CompanyId,
                    c.CompanyName
                })
                .ToListAsync(ct);

            var result = baseQuery
                .Select(c => new AdminTopCompanyDto
                {
                    CompanyId = c.CompanyId,
                    CompanyName = c.CompanyName,
                    Owners = ownersMap.TryGetValue(c.CompanyId, out var os) ? os : new List<string>(),
                    EmployeesCount = empMap.TryGetValue(c.CompanyId, out var e) ? e : 0,
                    OpenJobsCount = jobsMap.TryGetValue(c.CompanyId, out var j) ? j : 0,
                })
                // الترتيب: الأكثر وظائف مفتوحة، ثم عدد الموظفين، ثم الاسم
                .OrderByDescending(x => x.OpenJobsCount)
                .ThenByDescending(x => x.EmployeesCount)
                .ThenBy(x => x.CompanyName)
                .Take(top)
                .ToList();

            return result;
        }
    }
    }
