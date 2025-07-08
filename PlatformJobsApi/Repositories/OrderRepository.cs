using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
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

        public async Task<List<Order>> GetOrdersByJobIdAsync(int jobId)
        {
            return await _context.Orders
                .Where(o => o.JobId == jobId)
                .Include(o => o.User)
                .ToListAsync();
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
            return await _context.Orders
                .Where(o => o.UserId == userId)
                .ToListAsync();
        }

    }
}
