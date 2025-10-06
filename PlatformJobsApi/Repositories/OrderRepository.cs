using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
namespace PlatformJobsApi.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly PlatformJobsContext _context;

        public OrderRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        public async Task<Order> AddOrderAsync(Order order)
        {
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<Order?> GetOrderByIdAsync(int orderId)
        {
            return await _context.Orders
                .Include(o => o.Job)
                .ThenInclude(j => j.Company)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
        }

        public async Task<List<Order>> GetOrdersByCompanyIdAsync(int companyId)
        {
            return await _context.Orders
                .Include(o => o.Job)
                .ThenInclude(j => j.Company)
                .Include(o => o.User)
                .Where(o => o.Job.CompanyId == companyId)
                .ToListAsync();
        }

        public async Task<List<Order>> GetOrdersByApplicantIdAsync(int userId)
        {
            return await _context.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.Job)
                .ThenInclude(j => j.Company)
                .ToListAsync();
        }

        public async Task UpdateOrderStatusAsync(Order order)
        {
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
        }
      

        public async Task<IEnumerable<Order>> GetOrdersByUserIdAsync(int userId)
        {
            return await _context.Orders.AsNoTracking()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.SubmittedAt)
                .ToListAsync();
        }

        public async Task<List<Order>> GetOrdersByJobIdAsync(int jobId)
        {
            return await _context.Orders.AsNoTracking()
                .Where(o => o.JobId == jobId)
                .Include(o => o.User) // لو تحتاج عرض اسم أو بيانات المستخدم
                .OrderByDescending(o => o.SubmittedAt)
                .ToListAsync();
        }


        // OrderRepository.cs
        public Task<Order?> GetOrderWithDetailsByIdAsync(int orderId) =>
            _context.Orders.AsNoTracking()
                .Include(o => o.Job)
                .Include(o => o.User)
                    .ThenInclude(u => u.UserProfile) // للصورة/معلومات إضافية
                .FirstOrDefaultAsync(o => o.OrderId == orderId);



     
        public Task<OrderDetailDto?> GetOrderDetailDtoByIdAsync(int orderId) =>
         _context.Orders.AsNoTracking()
             .Where(o => o.OrderId == orderId)
             .Select(o => new OrderDetailDto
             {
                 OrderId = o.OrderId,
                 JobId = o.JobId,
                 JobTitle = o.Job != null ? o.Job.Title : "—",
                 UserId = o.UserId,
                 ApplicantFullName =
                     o.User != null
                         ? (o.User.FullName ?? o.User.FullName ?? o.User.Email ?? "—")
                         : "—",
                 ResumePath = o.ResumePath,
                 SubmittedAt = o.SubmittedAt,
                 OrderStatus = o.OrderStatus
             })
             .FirstOrDefaultAsync();

        // OrderRepository.cs
        public async Task<List<OrderSummaryDto>> GetUserOrderSummariesAsync(int userId) =>
            await _context.Orders.AsNoTracking()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.SubmittedAt)
                .Select(o => new OrderSummaryDto
                {
                    OrderId = o.OrderId,
                    JobId = o.JobId,
                    UserId = o.UserId,
                    ResumePath = o.ResumePath,
                    JobTitle = o.Job != null ? o.Job.Title : "—",
                    ApplicantFullName = o.User != null
                        ? (o.User.FullName ?? o.User.FullName ?? o.User.Email ?? "—")
                        : "—",
                    SubmittedAt = o.SubmittedAt,
                    OrderStatus = o.OrderStatus
                })
                .ToListAsync();



        public async Task<Order> AddOrderUniqueAsync(int userId, int jobId, string? resumePath)
        {
            var order = new Order
            {
                UserId = userId,
                JobId = jobId,
                ResumePath = resumePath,
                OrderStatus = "Submitted"
            };

            _context.Orders.Add(order);
            try
            {
                await _context.SaveChangesAsync();
                return order;
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                // موجود مسبقًا
                throw new InvalidOperationException("ALREADY_APPLIED", ex);
            }
        }

        public Task<bool> HasAppliedAsync(int userId, int jobId) =>
        _context.Orders.AnyAsync(o => o.UserId == userId && o.JobId == jobId);

        // ✅ جديد: جلب السجلّ (إن وُجد) لمستخدم+وظيفة
        public Task<Order?> GetByUserAndJobAsync(int userId, int jobId) =>
            _context.Orders.AsNoTracking()
                .FirstOrDefaultAsync(o => o.UserId == userId && o.JobId == jobId);

        // ✅ جديد: جميع معرفات الوظائف التي قدّم عليها المستخدم
        public async Task<List<int>> GetAppliedJobIdsAsync(int userId) =>
            await _context.Orders.AsNoTracking()
                .Where(o => o.UserId == userId)
                .Select(o => o.JobId)
                .ToListAsync();



        private static bool IsUniqueViolation(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sqlEx)
            {
                // 2601: Cannot insert duplicate key row in object with unique index
                // 2627: Violation of UNIQUE KEY constraint
                return sqlEx.Number == 2601 || sqlEx.Number == 2627;
            }
            return false;
        }

        public async Task<bool> DeleteOrderAsync(int userId, int orderId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null) return false;
            if (order.UserId != userId) return false; // حماية الملكية

            // (اختياري) امنع الحذف لو تم التوظيف
            if (string.Equals(order.OrderStatus, "Hired", StringComparison.OrdinalIgnoreCase))
                return false;

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            return true;
        }


    }
}
