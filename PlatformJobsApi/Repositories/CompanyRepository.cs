using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories
{
    public class CompanyRepository : ICompanyRepository
    {
        private readonly PlatformJobsContext _context;

        public CompanyRepository(PlatformJobsContext context)
        {
            _context = context;
        }

        // --- Checks ---
        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Companies.AnyAsync(c => c.Email == email);
        }

        public async Task<bool> CompanyNameExistsAsync(string name)
        {
            return await _context.Companies.AnyAsync(c => c.CompanyName == name);
        }

        // --- CRUD ---
        public async Task<Company> AddCompanyAsync(Company company)
        {
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            return company;
        }

        public async Task<Company?> GetCompanyByIdAsync(int companyId)
        {
            return await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
        }

        public async Task<Company?> GetCompanyByIdWithIncludesAsync(int companyId)
        {
            return await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                    .ThenInclude(cu => cu.User)
                .Include(c => c.CompanyUsers)
                    .ThenInclude(cu => cu.Role)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
            
    
        }

        public async Task<Company> UpdateCompanyAsync(Company company)
        {
            _context.Companies.Update(company);
            await _context.SaveChangesAsync();
            return company;
        }

        public async Task<bool> DeleteCompanyAsync(int companyId)
        {
            var company = await _context.Companies.FindAsync(companyId);
            if (company == null)
                return false;

            _context.Companies.Remove(company);
            await _context.SaveChangesAsync();
            return true;
        }

        // --- Lists / Summaries ---
        public async Task<IEnumerable<Company>> GetAllCompaniesAsync()
        {
            return await _context.Companies.ToListAsync();
        }

        public async Task<IEnumerable<Company>> GetCompanySummariesAsync()
        {
            // يمكنك تخصيص Select لإرجاع بيانات أقل (مثلاً: Id + Name + Industry + LogoUrl)
            return await _context.Companies
                .Select(c => new Company
                {
                    CompanyId = c.CompanyId,
                    CompanyName = c.CompanyName,
                    Industry = c.Industry,
                    AddressCity = c.AddressCity,
                    LogoUrl = c.LogoUrl
                })
                .ToListAsync();
        }

        public async Task<Company?> GetCompanyDetailAsync(int companyId)
        {
            return await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);
        }

        // --- Stats ---
        public async Task<(int JobsCount, int TeamCount, double? AvgRating)> GetCompanyStatsAsync(int companyId)
        {
            var company = await _context.Companies
                .Include(c => c.Jobs)
                .Include(c => c.CompanyUsers)
                .FirstOrDefaultAsync(c => c.CompanyId == companyId);

            if (company == null)
                return (0, 0, null);

            int jobsCount = company.Jobs?.Count ?? 0;
            int teamCount = company.CompanyUsers?.Count ?? 0;
            double? avgRating = null; // ضع حساب التقييم إذا كان عندك جدول Reviews/Feedback

            return (jobsCount, teamCount, avgRating);
        }


        private async Task<int> GetOwnerRoleIdAsync()
        {
            // يعتمد على Role.Name = "Owner" (حسّاس لحالة الحروف؟ استعمل NormalizedName لو موجود)
            var roleId = await _context.Roles
                .Where(r => r.RoleName == "Owner")
                .Select(r => r.RoleId)
                .FirstOrDefaultAsync();

            if (roleId == 0)
            {
                // فfallback لو ما فيه Role بالاسم (اختياري: اقرأ من إعدادات)
                // throw new InvalidOperationException("OWNER_ROLE_NOT_FOUND");
            }
            return roleId;
        }

        public async Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId)
        {
            var ownerRoleId = await GetOwnerRoleIdAsync();
            return await _context.CompanyUsers.AsNoTracking()
                .AnyAsync(cu => cu.UserId == userId
                             && cu.CompanyId == companyId
                             && (cu.Role.RoleName == "Owner"
                                 || (ownerRoleId != 0 && cu.RoleId == ownerRoleId)));
        }

        public async Task<int[]> GetOwnedCompanyIdsAsync(int userId)
        {
            var ownerRoleId = await GetOwnerRoleIdAsync();
            return await _context.CompanyUsers.AsNoTracking()
                .Where(cu => cu.UserId == userId
                          && (cu.Role.RoleName == "Owner"
                              || (ownerRoleId != 0 && cu.RoleId == ownerRoleId)))
                .Select(cu => cu.CompanyId)
                .Distinct()
                .ToArrayAsync();
        }

        public async Task<int?> GetCompanyApplicationsCountAsync(int companyId)
        {
            // تأكد من وجود الشركة
            var exists = await _context.Companies.AnyAsync(c => c.CompanyId == companyId);
            if (!exists) return null;

            // حساب عدد الطلبات من جميع الوظائف التابعة للشركة
            var count = await _context.Orders
                .Where(jo => jo.Job.CompanyId == companyId)
                .CountAsync();

            return count;
        }

        public async Task<(List<CompanyListDto> Companies, int TotalCount)> GetCompaniesWithStatsAsync(
            CompanySearchParams searchParams)
        {
            var query = _context.Companies.AsQueryable();

            // البحث في الاسم، الصناعة، أو الموقع
            if (!string.IsNullOrWhiteSpace(searchParams.SearchTerm))
            {
                var searchTerm = searchParams.SearchTerm.ToLower();
                query = query.Where(c =>
                    c.CompanyName.ToLower().Contains(searchTerm) ||
                    (c.Industry != null && c.Industry.ToLower().Contains(searchTerm)) ||
                    (c.AddressCity != null && c.AddressCity.ToLower().Contains(searchTerm)) ||
                    (c.AddressState != null && c.AddressState.ToLower().Contains(searchTerm)));
            }

            // الفلاتر
            if (!string.IsNullOrWhiteSpace(searchParams.Industry))
                query = query.Where(c => c.Industry == searchParams.Industry);

            if (!string.IsNullOrWhiteSpace(searchParams.AddressCity))
                query = query.Where(c => c.AddressCity == searchParams.AddressCity);

            if (!string.IsNullOrWhiteSpace(searchParams.SizeRange))
                query = query.Where(c => c.SizeRange == searchParams.SizeRange);

            // العدد الكلي قبل الـ Pagination
            var totalCount = await query.CountAsync();

            // الترتيب - استخدام ?? للتعامل مع null
            var isDescending = searchParams.IsDescending ?? true;

            query = searchParams.SortBy?.ToLower() switch
            {
                "name" => isDescending
                    ? query.OrderByDescending(c => c.CompanyName)
                    : query.OrderBy(c => c.CompanyName),
                "rating" => isDescending
                    ? query.OrderByDescending(c => c.CompanyReviews.Average(r => (decimal?)r.Rating) ?? 0)
                    : query.OrderBy(c => c.CompanyReviews.Average(r => (decimal?)r.Rating) ?? 0),
                "jobs" => isDescending
                    ? query.OrderByDescending(c => c.Jobs.Count(j => j.JobStatus == "Active"))
                    : query.OrderBy(c => c.Jobs.Count(j => j.JobStatus == "Active")),
                _ => query.OrderByDescending(c => c.CompanyId)
            };

            // Pagination وجلب البيانات
            var companies = await query
                .Skip((searchParams.PageNumber - 1) * searchParams.PageSize)
                .Take(searchParams.PageSize)
                .Select(c => new CompanyListDto
                {
                    CompanyId = c.CompanyId,
                    CompanyName = c.CompanyName,
                    Industry = c.Industry ?? "",
                    AddressCity = c.AddressCity ?? "",
                    AddressState = c.AddressState ?? "",
                    AddressCountry = c.AddressCountry ?? "",
                    LogoUrl = c.LogoUrl ?? "",
                    SizeRange = c.SizeRange,
                    FoundedYear = c.FoundedYear,
                    AverageRating = c.CompanyReviews.Any()
                        ? Math.Round(c.CompanyReviews.Average(r => (decimal)r.Rating.Value), 1)
                        : 0,
                    TotalReviews = c.CompanyReviews.Count,
                    ActiveJobsCount = c.Jobs.Count(j => j.JobStatus == "Active")
                })
                .ToListAsync();

            return (companies, totalCount);
        }

        // =====================================================
        // تفاصيل الشركة الكاملة
        // =====================================================
        public async Task<CompanyDetailDto?> GetCompanyFullDetailsAsync(int companyId)
        {
            // 1) معلومات الشركة الأساسية (بدون Includes)
            var baseCompany = await _context.Companies
                .AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => new
                {
                    c.CompanyId,
                    c.CompanyName,
                    c.Industry,
                    c.Description,
                    c.Email,
                    c.Phone,
                    c.Website,
                    c.AddressCity,
                    c.AddressState,
                    c.AddressCountry,
                    c.LogoUrl,
                    c.SizeRange,
                    c.FoundedYear
                })
                .FirstOrDefaultAsync();

            if (baseCompany == null) return null;

            // 2) TeamCount (عدد أعضاء الفريق المميّزين حسب UserId)
            var teamCount = await _context.CompanyUsers
                .AsNoTracking()
                .Where(cu => cu.CompanyId == companyId)
                .Select(cu => cu.UserId)
                .Distinct()
                .CountAsync();

            // 3) JobsCount (عدد الوظائف النشطة)
            var jobsCount = await _context.Jobs
                .AsNoTracking()
                .Where(j => j.CompanyId == companyId && j.JobStatus == "Active") // <-- وحّد الحالة
                .CountAsync();

            // 4) إحصائيات التقييم (Average + توزيع النجوم)
            var ratings = await _context.CompanyReviews
                .AsNoTracking()
                .Where(r => r.CompanyId == companyId && r.Rating.HasValue)
                .Select(r => r.Rating!.Value)
                .ToListAsync();

            var ratingStats = new CompanyRatingStatsDto();
            if (ratings.Count > 0)
            {
                ratingStats.AverageRating = Math.Round((decimal)ratings.Average(), 1);
                ratingStats.TotalReviews = ratings.Count;
                ratingStats.FiveStarsCount = ratings.Count(v => v == 5);
                ratingStats.FourStarsCount = ratings.Count(v => v == 4);
                ratingStats.ThreeStarsCount = ratings.Count(v => v == 3);
                ratingStats.TwoStarsCount = ratings.Count(v => v == 2);
                ratingStats.OneStarCount = ratings.Count(v => v == 1);
            }
            else
            {
                ratingStats = new CompanyRatingStatsDto
                {
                    AverageRating = 0,
                    TotalReviews = 0,
                    FiveStarsCount = 0,
                    FourStarsCount = 0,
                    ThreeStarsCount = 0,
                    TwoStarsCount = 0,
                    OneStarCount = 0
                };
            }

            // 5) المراجعات (مثال: آخر 20 مراجعة)
            var reviews = await _context.CompanyReviews
                .AsNoTracking()
                .Where(r => r.CompanyId == companyId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(20)
                .Select(r => new CompanyReviewDto
                {
                    ReviewId = r.ReviewId,
                    Rating = r.Rating ?? 0,
                    ReviewText = r.ReviewText ?? "",
                    CreatedAt = r.CreatedAt,
                    UserId = r.UserId,
                    UserFullName = r.User.FullName,
                    UserProfilePhoto = r.User.UserProfile.ProfilePhoto
                })
                .ToListAsync();

            // 6) الوظائف النشطة
            var activeJobs = await _context.Jobs
                .AsNoTracking()
                .Where(j => j.CompanyId == companyId && j.JobStatus == "Open") // <-- وحّد الحالة
                .OrderByDescending(j => j.PostedAt)
                .Select(j => new CompanyJobDto
                {
                    JobId = j.JobId,
                    Title = j.Title,
                    JobType = j.JobType,
                    ExperienceLevel = j.ExperienceLevel,
                    IsRemote = j.IsRemote,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    AddressCity = j.LocationCity ?? "",
                    AddressState = j.LocationState ?? "",
                    PostedAt = j.PostedAt,
                    JobDeadline = j.JobDeadline,
                    // عدّ المتقدمين بدون تحميل Orders:
                    ApplicantsCount = _context.Orders.Count(o => o.JobId == j.JobId)
                })
                .ToListAsync();

            // 7) بناء الـ DTO النهائي
            var dto = new CompanyDetailDto
            {
                CompanyId = baseCompany.CompanyId,
                CompanyName = baseCompany.CompanyName,
                Industry = baseCompany.Industry,
                Description = baseCompany.Description,
                Email = baseCompany.Email,
                Phone = baseCompany.Phone,
                Website = baseCompany.Website,
                AddressCity = baseCompany.AddressCity,
                AddressState = baseCompany.AddressState,
                AddressCountry = baseCompany.AddressCountry,
                LogoUrl = baseCompany.LogoUrl,
                SizeRange = baseCompany.SizeRange,
                FoundedYear = baseCompany.FoundedYear,

                // ملخصات
                JobsCount = jobsCount,
                TeamCount = teamCount,

                // تفاصيل
                RatingStats = ratingStats,
                Reviews = reviews,
                ActiveJobs = activeJobs
            };

            return dto;
        }
        // =====================================================
        // إحصائيات التقييمات
        // =====================================================

        public async Task<CompanyRatingStatsDto> GetCompanyRatingStatsAsync(int companyId)
        {
            var reviews = await _context.CompanyReviews
                .Where(r => r.CompanyId == companyId && r.Rating.HasValue)
                .Select(r => r.Rating.Value)
                .ToListAsync();

            if (!reviews.Any())
            {
                return new CompanyRatingStatsDto
                {
                    AverageRating = 0,
                    TotalReviews = 0,
                    FiveStarsCount = 0,
                    FourStarsCount = 0,
                    ThreeStarsCount = 0,
                    TwoStarsCount = 0,
                    OneStarCount = 0
                };
            }

            return new CompanyRatingStatsDto
            {
                AverageRating = Math.Round((decimal)reviews.Average(), 1),
                TotalReviews = reviews.Count,
                FiveStarsCount = reviews.Count(r => r == 5),
                FourStarsCount = reviews.Count(r => r == 4),
                ThreeStarsCount = reviews.Count(r => r == 3),
                TwoStarsCount = reviews.Count(r => r == 2),
                OneStarCount = reviews.Count(r => r == 1)
            };
        }

        // =====================================================
        // المراجعات
        // =====================================================

        public async Task<List<CompanyReviewDto>> GetCompanyReviewsAsync(
            int companyId,
            int pageNumber = 1,
            int pageSize = 10)
        {
            return await _context.CompanyReviews
                .Where(r => r.CompanyId == companyId)
                .Include(r => r.User)
                    .ThenInclude(u => u.UserProfile)
                .OrderByDescending(r => r.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new CompanyReviewDto
                {
                    ReviewId = r.ReviewId,
                    Rating = r.Rating ?? 0,
                    ReviewText = r.ReviewText ?? "",
                    CreatedAt = r.CreatedAt,
                    UserId = r.UserId,
                    UserFullName = r.User.FullName,
                    UserProfilePhoto = r.User.UserProfile.ProfilePhoto,
                })
                .ToListAsync();
        }

        public async Task<CompanyReview?> GetUserReviewForCompanyAsync(int userId, int companyId)
        {
            return await _context.CompanyReviews
                .FirstOrDefaultAsync(r => r.UserId == userId && r.CompanyId == companyId);
        }

        public async Task<CompanyReview?> GetReviewByIdAsync(int reviewId)
        {
            return await _context.CompanyReviews
                .Include(r => r.User)
                    .ThenInclude(u => u.UserProfile)
                .FirstOrDefaultAsync(r => r.ReviewId == reviewId);
        }

        public async Task<CompanyReview> AddReviewAsync(CompanyReview review)
        {
            _context.CompanyReviews.Add(review);
            await _context.SaveChangesAsync();
            return review;
        }

        public async Task<CompanyReview> UpdateReviewAsync(CompanyReview review)
        {
            _context.CompanyReviews.Update(review);
            await _context.SaveChangesAsync();
            return review;
        }

        public async Task<bool> DeleteReviewAsync(int reviewId)
        {
            var review = await _context.CompanyReviews.FindAsync(reviewId);
            if (review == null)
                return false;

            _context.CompanyReviews.Remove(review);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<decimal> GetCompanyAverageRatingAsync(int companyId)
        {
            var ratings = await _context.CompanyReviews
                .Where(r => r.CompanyId == companyId && r.Rating.HasValue)
                .Select(r => r.Rating.Value)
                .ToListAsync();

            return ratings.Any() ? Math.Round((decimal)ratings.Average(), 1) : 0;
        }

        // =====================================================
        // الوظائف النشطة
        // =====================================================

        public async Task<List<CompanyJobDto>> GetCompanyActiveJobsAsync(int companyId)
        {
            return await _context.Jobs
                .Where(j => j.CompanyId == companyId && j.JobStatus == "Open")
                .Select(j => new CompanyJobDto
                {
                    JobId = j.JobId,
                    Title = j.Title,
                    JobType = j.JobType,
                    ExperienceLevel = j.ExperienceLevel,
                    IsRemote = j.IsRemote,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    AddressCity = j.LocationCity ?? "",
                    AddressState = j.LocationState ?? "",
                    PostedAt = j.PostedAt,
                    JobDeadline = j.JobDeadline,
                    ApplicantsCount = j.Orders.Count
                })
                .OrderByDescending(j => j.PostedAt)
                .ToListAsync();
        }
    }
}