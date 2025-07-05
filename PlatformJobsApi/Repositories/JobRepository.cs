using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Jobs;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services;

namespace PlatformJobsApi.Repositories
{
    public class JobRepository : IJobRepository
    {
        private readonly PlatformJobsContext _context;

        public JobRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        public async Task<Job> AddJobAsync(Job job)
        {
            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();
            await _context.Entry(job).Reference(j => j.Company).LoadAsync();
            return job;
        }

        public async Task<Job?> GetJobByIdAsync(int jobId)
        {
            return await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.JobId == jobId);
        }

        public async Task<List<Job>> GetJobsByCompanyIdAsync(int companyId)
        {
            return await _context.Jobs
                .Where(j => j.CompanyId == companyId)
                .Include(j => j.Company)
                .ToListAsync();
        }


        public async Task UpdateJobAsync(Job job)
        {
            _context.Jobs.Update(job);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteJobAsync(Job job)
        {
            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
        }


        public async Task<List<Job>> SearchJobsAsync(JobSearchDto dto)
        {
            var query = _context.Jobs
                .Include(j => j.Company)
                .AsQueryable();

            if (!string.IsNullOrEmpty(dto.Keyword))
            {
                var keyword = dto.Keyword.ToLower();
                query = query.Where(j =>
                    j.Title.ToLower().Contains(keyword) ||
                    (j.Company != null && j.Company.CompanyName.ToLower().Contains(keyword)) ||
                    (j.Description != null && j.Description.ToLower().Contains(keyword))
                );
            }

            if (!string.IsNullOrEmpty(dto.City))
            {
                query = query.Where(j => j.LocationCity != null && j.LocationCity.ToLower() == dto.City.ToLower());
            }

            if (!string.IsNullOrEmpty(dto.JobType))
            {
                query = query.Where(j => j.JobType == dto.JobType);
            }

            if (dto.MinSalary.HasValue)
            {
                query = query.Where(j => j.SalaryMin >= dto.MinSalary.Value);
            }

            if (dto.IsRemote.HasValue)
            {
                query = query.Where(j => j.IsRemote == dto.IsRemote.Value);
            }

            return await query.OrderByDescending(j => j.PostedAt).ToListAsync();
        }

    }
}
