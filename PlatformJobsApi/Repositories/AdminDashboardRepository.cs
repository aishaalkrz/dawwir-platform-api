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

            // ===== Users aggregate =====
            var usersAgg = await _db.Users.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Active = g.Count(u => u.IsActive),
                    Suspended = g.Count(u => !u.IsActive)
                })
                .FirstOrDefaultAsync(ct) ?? new { Total = 0, Active = 0, Suspended = 0 };

            // ===== Companies aggregate =====
            var companiesAgg = await _db.Companies.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Approved = g.Count(c => c.CompanyStatus == "Approved"),
                    Pending = g.Count(c => c.CompanyStatus == "Pending"),
                    Suspended = g.Count(c => c.CompanyStatus == "Suspended")
                })
                .FirstOrDefaultAsync(ct) ?? new { Total = 0, Approved = 0, Pending = 0, Suspended = 0 };

            // ===== Jobs aggregate =====
            var jobsAgg = await _db.Jobs.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Open = g.Count(j => j.JobStatus == "open"),
                    Closed = g.Count(j => j.JobStatus == "closed" || j.JobStatus == "filled")
                })
                .FirstOrDefaultAsync(ct) ?? new { Total = 0, Open = 0, Closed = 0 };

            // ===== Orders aggregate =====
            var ordersAgg = await _db.Orders.AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Hired = g.Count(o => o.OrderStatus == "hired"),
                    Rejected = g.Count(o => o.OrderStatus == "rejected"),
                    NewLast7 = g.Count(o => o.SubmittedAt >= sevenDaysAgo)
                })
                .FirstOrDefaultAsync(ct) ?? new { Total = 0, Hired = 0, Rejected = 0, NewLast7 = 0 };

            // ===== Roles breakdown (تسلسلي بلا WhenAll) =====
            var adminIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null && ur.Role.RoleScope == "System" && ur.Role.RoleName == "Admin")
                .Select(ur => ur.UserId).Distinct().ToListAsync(ct);

            var ownerIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null && ur.Role.RoleScope == "Company" && ur.Role.RoleName == "Owner")
                .Select(ur => ur.UserId).Distinct().ToListAsync(ct);

            var employeeIdsAll = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null && ur.Role.RoleScope == "Company" && ur.Role.RoleName != "Employee")
                .Select(ur => ur.UserId).Distinct().ToListAsync(ct);

            var systemUserIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null && ur.Role.RoleScope == "System" && ur.Role.RoleName == "User")
                .Select(ur => ur.UserId).Distinct().ToListAsync(ct);

            var systemCompanyIds = await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.Role != null && ur.Role.RoleScope == "System" && ur.Role.RoleName == "Company")
                .Select(ur => ur.UserId).Distinct().ToListAsync(ct);

            var systemUsersCombined = systemUserIds.Concat(systemCompanyIds).Distinct().ToList();

            // أولوية: Admin > Owner > Employees > User
            var adminsSet = adminIds.ToHashSet();
            var ownersSet = ownerIds.Where(id => !adminsSet.Contains(id)).ToHashSet();
            var employeesSet = employeeIdsAll.Where(id => !adminsSet.Contains(id) && !ownersSet.Contains(id)).ToHashSet();
            var usersSet = systemUsersCombined.Where(id => !adminsSet.Contains(id) && !ownersSet.Contains(id) && !employeesSet.Contains(id)).ToHashSet();

            var breakdown = new RolesBreakdownDto
            {
                SystemAdmins = adminsSet.Count,
                CompanyOwners = ownersSet.Count,
                CompanyEmployees = employeesSet.Count,
                SystemUsers = usersSet.Count
            };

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

            dto.rolesBreakdown = breakdown; // PascalCase في C# → camelCase في JSON
            return dto;
        }

    }
}