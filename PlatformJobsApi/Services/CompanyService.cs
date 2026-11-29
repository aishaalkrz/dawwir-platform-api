using PlatformJobsApi.Services.Files;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.DTOs.Auth.Login; // لاستخدام RoleDto في التحقق
using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Review;
using PlatformJobsApi.DTOs.UserProfile;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly ICompanyUserRepository _companyUserRepository;
        private readonly IUserRoleRepository _userRoleRepository;
        private readonly IUserRepository _userRepository;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<CompanyService> _logger;

        // القيم المسموحة لحجم الشركة (مطابقة لقيود قاعدة البيانات)
        private static readonly HashSet<string> AllowedSizeRanges = new(StringComparer.OrdinalIgnoreCase)
        {
            "1-10","11-50","51-200","201-500","501-1000","1000+","10000+"
        };

        public CompanyService(
            ICompanyRepository companyRepository,
            ICompanyUserRepository companyUserRepository,
            IUserRoleRepository userRoleRepository,
            IUserRepository userRepository,
            IWebHostEnvironment env,
            ILogger<CompanyService> logger)
        {
            _companyRepository = companyRepository;
            _companyUserRepository = companyUserRepository;
            _userRoleRepository = userRoleRepository;
            _userRepository = userRepository;
            _env = env;
            _logger = logger;
        }

        // Helper: هل لدى المستخدم أحد هذه الأدوار في شركة معيّنة؟
        private async Task<bool> HasCompanyRoleAsync(int userId, int companyId, params string[] allowedRoles)
        {
            var roles = await _companyUserRepository.GetCompanyRolesForUserAsync(userId);
            if (roles == null || roles.Count == 0) return false;

            return roles.Any(r =>
                r.RoleScope.Equals("Company", StringComparison.OrdinalIgnoreCase) &&
                r.CompanyId == companyId &&
                allowedRoles.Any(ar => ar.Equals(r.RoleName, StringComparison.OrdinalIgnoreCase)));
        }

        public async Task<CompanyDetailDto?> GetCompanyByIdAsync(int companyId)
        {
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return null;

            var stats = await _companyRepository.GetCompanyStatsAsync(companyId);

            return new CompanyDetailDto
            {
                CompanyId = company.CompanyId,
                CompanyName = company.CompanyName,
                Industry = company.Industry,
                AddressCity = company.AddressCity,
                AddressState = company.AddressState,
                AddressCountry = company.AddressCountry,
                Email = company.Email,
                Phone = company.Phone,
                Website = company.Website,
                LogoUrl = company.LogoUrl,
                SizeRange = company.SizeRange,
                FoundedYear = company.FoundedYear,
                Description = company.Description,

                JobsCount = stats.JobsCount,
                TeamCount = stats.TeamCount,
                AvgRating = stats.AvgRating
            };
        }

        public async Task<IEnumerable<CompanySummaryDto>> GetCompaniesAsync()
        {
            var companies = await _companyRepository.GetAllCompaniesAsync();
            return companies.Select(c => new CompanySummaryDto
            {
                CompanyId = c.CompanyId,
                CompanyName = c.CompanyName,
                Industry = c.Industry,
                AddressCity = c.AddressCity,
                SizeRange = c.SizeRange
            });
        }

        public async Task<CompanyDetailDto?> UpdateCompanyAsync(int companyId, UpdateCompanyDto dto, int actorUserId)
        {
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return null;

            // صلاحيات: Owner أو HR
            var canEdit = await HasCompanyRoleAsync(actorUserId, companyId, "Owner", "HR");
            if (!canEdit)
                throw new UnauthorizedAccessException("You do not have permission to update this company.");

            // تحقّق SizeRange إن وصل (وإلا لا تغيّر)
            if (dto.SizeRange != null)
            {
                var s = dto.SizeRange.Trim();
                if (string.IsNullOrEmpty(s)) throw new ArgumentException("SizeRange must not be empty.");
                if (!AllowedSizeRanges.Contains(s)) throw new ArgumentException("Invalid size range.");
                company.SizeRange = s;
            }

            // سنة التأسيس إن وصلت
            if (dto.FoundedYear.HasValue)
            {
                var y = dto.FoundedYear.Value;
                var max = DateTime.UtcNow.Year + 1;
                if (y < 1800 || y > max) throw new ArgumentException("FoundedYear is out of range.");
                company.FoundedYear = y;
            }

            // Website إن وصل → طبّع البروتوكول وتحقق من صحة الـURL
            if (dto.Website != null)
                company.Website = NormalizeWebsite(dto.Website); // قد تعود null لو فاضي

            // LogoUrl إن وصل
            if (dto.LogoUrl != null)
                company.LogoUrl = NormalizeOrNull(dto.LogoUrl);

            // باقي الحقول النصّية (التفريغ = null)
            if (dto.Industry != null) company.Industry = NormalizeOrNull(dto.Industry);
            if (dto.AddressCity != null) company.AddressCity = NormalizeOrNull(dto.AddressCity);
            if (dto.AddressState != null) company.AddressState = NormalizeOrNull(dto.AddressState);
            if (dto.AddressCountry != null) company.AddressCountry = NormalizeOrNull(dto.AddressCountry);
            if (dto.Phone != null) company.Phone = NormalizeOrNull(dto.Phone);
            if (dto.Description != null) company.Description = NormalizeOrNull(dto.Description);

            await _companyRepository.UpdateCompanyAsync(company);

            // IMPORTANT: ارجع الـDTO الكامل الموحّد
            return await GetCompanyByIdAsync(companyId);
        }

        public async Task<bool> DeleteCompanyAsync(int companyId, int actorUserId)
        {
            // صلاحيات: Owner فقط
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");
            if (!isOwner)
                throw new UnauthorizedAccessException("Only the owner can delete the company.");

            return await _companyRepository.DeleteCompanyAsync(companyId);
        }

        public async Task<bool> ChangeCompanyNameAsync(int companyId, ChangeCompanyNameDto dto, int actorUserId)
        {
            // صلاحيات: Owner فقط
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");
            if (!isOwner)
                throw new UnauthorizedAccessException("Only the owner can change the company name.");

            if (string.IsNullOrWhiteSpace(dto.CompanyName))
                throw new ArgumentException("Company name must not be empty.");

            var newName = dto.CompanyName.Trim();
            if (await _companyRepository.CompanyNameExistsAsync(newName))
                throw new InvalidOperationException("Company name already exists.");

            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return false;

            company.CompanyName = newName;
            await _companyRepository.UpdateCompanyAsync(company);
            return true;
        }
        public async Task<bool> AddCompanyUserAsync(int companyId, AddCompanyUserDto dto, int actorUserId)
        {
            // Owner فقط
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner" , "HR");
            if (!isOwner)
                throw new UnauthorizedAccessException("Only the owner can add team members.");

            // تأكد أن الشركة موجودة
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return false;

            // حوّل الإيميل إلى UserId إن وُجد
            int targetUserId;
            if (!string.IsNullOrWhiteSpace(dto.Email))
            {
                var email = dto.Email.Trim().ToLowerInvariant();
                var user = await _userRepository.GetByEmailAsync(email);
                if (user == null)
                    throw new InvalidOperationException("User with given email was not found.");
                targetUserId = user.UserId;
            }
            else if (dto.UserId is int uid && uid > 0)
            {
                targetUserId = uid;
            }
            else
            {
                throw new ArgumentException("You must provide either Email or UserId.");
            }

            // جلب الدور والتحقق من نطاقه (Company)
            var role = await _userRoleRepository.GetRoleByIdAsync(dto.RoleId);
            if (role == null)
                throw new InvalidOperationException("Role not found.");
            if (!string.Equals(role.RoleScope, "Company", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Role must be a Company-scoped role (e.g., HR or Recruiter).");

            if (string.Equals(role.RoleName, "Owner", StringComparison.OrdinalIgnoreCase) &&
                !await HasCompanyRoleAsync(actorUserId, companyId, "Owner"))
                throw new UnauthorizedAccessException("Only an Owner can assign the Owner role.");

            // منع التكرار: هل العضو موجود أصلًا في هذه الشركة؟
            var alreadyMember = await _companyUserRepository
                .QueryCompanyUsers(companyId)
                .AnyAsync(cu => cu.UserId == targetUserId);
            if (alreadyMember)
                throw new InvalidOperationException("User is already a member of this company.");

            await _companyUserRepository.AddUserToCompanyAsync(new CompanyUser
            {
                CompanyId = companyId,
                UserId = targetUserId,
                RoleId = role.RoleId,
                CreatedAt = DateTime.UtcNow
            });

            return true;
        }

        public async Task<IEnumerable<CompanyTeamMemberDto>?> GetCompanyTeamAsync(int companyId)
        {
            var company = await _companyRepository.GetCompanyByIdWithIncludesAsync(companyId);
            if (company == null) return null;

            return company.CompanyUsers.Select(cu => new CompanyTeamMemberDto
            {
                CompanyUserId = cu.CompanyUserId,
                UserId = cu.UserId,
                FullName = cu.User?.FullName ?? string.Empty,
                Email = cu.User?.Email ?? string.Empty,
                RoleId = cu.RoleId,
                RoleName = cu.Role?.RoleName ?? string.Empty,
                JoinedAt = cu.CreatedAt,
                ProfilePhoto = cu.User?.UserProfile ?.ProfilePhoto ?? string.Empty,
            });
        }
        public async Task<bool> RemoveCompanyUserAsync(int companyId, int companyUserId, int actorUserId)
        {
            // Owner فقط يحق له الحذف (أبقِ هذا الشرط كما عندك)
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");
            if (!isOwner) throw new UnauthorizedAccessException("Only the owner can remove team members.");

            // جيب الهدف
            var target = await _companyUserRepository
                .QueryCompanyUsers(companyId)
                .FirstOrDefaultAsync(x => x.CompanyUserId == companyUserId);

            if (target == null) return false;

            // امنع حذف نفسك
            if (target.UserId == actorUserId)
                throw new InvalidOperationException("You cannot remove yourself.");

            // امنع حذف الـOwner الوحيد
            var isTargetOwner = string.Equals(target.Role.RoleName, "Owner", StringComparison.OrdinalIgnoreCase);
            if (isTargetOwner)
            {
                var ownersCount = await _companyUserRepository
                    .QueryCompanyUsers(companyId)
                    .CountAsync(x => x.Role.RoleName == "Owner");

                if (ownersCount <= 1)
                    throw new InvalidOperationException("Cannot remove the only owner of the company.");
            }

            return await _companyUserRepository.RemoveUserFromCompanyAsync(companyId, companyUserId);
        }


        // تحديث دور عضو في فريق الشركة
        public async Task<bool> UpdateCompanyUserAsync(int companyId, int companyUserId, UpdateCompanyUserRoleDto dto,int actorUserId)
        {
            // 1) صلاحيات: Owner أو HR
            var canEdit = await HasCompanyRoleAsync(actorUserId, companyId, "Owner", "HR");
            if (!canEdit)
                throw new UnauthorizedAccessException("You do not have permission to update team roles.");

            // 2) التحقق من وجود العضو الهدف ضمن الشركة
            var target = await _companyUserRepository
                .QueryCompanyUsers(companyId)
                .Include(x => x.Role)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.CompanyUserId == companyUserId);

            if (target == null) return false;

            // 3) جلب الدور الجديد والتحقق من النطاق
            var newRole = await _userRoleRepository.GetRoleByIdAsync(dto.RoleId);
            if (newRole == null)
                throw new InvalidOperationException("Role not found.");

            if (!string.Equals(newRole.RoleScope, "Company", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Role must be a Company-scoped role.");

            // 4) قواعد Owner
            bool targetIsOwner = string.Equals(target.Role?.RoleName, "Owner", StringComparison.OrdinalIgnoreCase);
            bool newRoleIsOwner = string.Equals(newRole.RoleName, "Owner", StringComparison.OrdinalIgnoreCase);
            bool actorIsOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");

            // ترقية إلى Owner مسموحة فقط للـ Owner
            if (newRoleIsOwner && !actorIsOwner)
                throw new UnauthorizedAccessException("Only an Owner can assign the Owner role.");

            if (target.RoleId == newRole.RoleId)
                return true;

            // منع إزالة آخر Owner
            if (targetIsOwner && !newRoleIsOwner)
            {
                var ownersCount = await _companyUserRepository
                    .QueryCompanyUsers(companyId)
                    .CountAsync(x => x.Role.RoleName == "Owner");

                if (ownersCount <= 1)
                    throw new InvalidOperationException("Cannot remove the only owner of the company.");
            }

            // منع السيناريو: الـ actor ينزل نفسه من Owner وهو آخر Owner
            if (target.UserId == actorUserId && targetIsOwner && !newRoleIsOwner)
            {
                var ownersCount = await _companyUserRepository
                    .QueryCompanyUsers(companyId)
                    .CountAsync(x => x.Role.RoleName == "Owner");

                if (ownersCount <= 1)
                    throw new InvalidOperationException("You cannot demote yourself as the only owner.");
            }

            // 5) التعديل
            // يفضّل يكون عندك مسار Repository للتحديث:
            var ok = await _companyUserRepository.UpdateUserRoleAsync(target.CompanyUserId, newRole.RoleId);
            return ok;
        }


        public async Task<int?> GetCompanyTeamCountAsync(int companyId)
        {
            // تأكيد وجود الشركة
            var exists = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (exists == null) return null;

            // الأفضل الاعتماد على Query قابلة للتوسعة
            var q = _companyUserRepository.QueryCompanyUsers(companyId); // IQueryable<CompanyUser>
            return await q.CountAsync();
        }

        public async Task<PagedResult<CompanyTeamMemberDto>?> GetCompanyTeamPagedAsync(
            int companyId, int pageIndex, int pageSize, string? search, string sortBy, string sortDir)
        {
            var exists = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (exists == null) return null;

            var q = _companyUserRepository.QueryCompanyUsers(companyId); 

            // فلترة
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                q = q.Where(cu =>
                    (cu.User != null && (
                        cu.User.FullName.ToLower().Contains(s) ||
                        cu.User.Email.ToLower().Contains(s)
                    )) ||
                    (cu.Role != null && cu.Role.RoleName.ToLower().Contains(s))
                );
            }

            // فرز
            var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
            q = (sortBy?.Trim()) switch
            {
                "FullName" => desc ? q.OrderByDescending(cu => cu.User!.FullName) : q.OrderBy(cu => cu.User!.FullName),
                "Email" => desc ? q.OrderByDescending(cu => cu.User!.Email) : q.OrderBy(cu => cu.User!.Email),
                "RoleName" => desc ? q.OrderByDescending(cu => cu.Role!.RoleName) : q.OrderBy(cu => cu.Role!.RoleName),
                "JoinedAt" => desc ? q.OrderByDescending(cu => cu.CreatedAt) : q.OrderBy(cu => cu.CreatedAt),
                _ => desc ? q.OrderByDescending(cu => cu.CreatedAt) : q.OrderBy(cu => cu.CreatedAt),
            };

            var total = await q.CountAsync();

            var skip = Math.Max(0, (pageIndex - 1) * pageSize);
            var items = await q.Skip(skip).Take(pageSize)
              .Select(cu => new CompanyTeamMemberDto
              {
                  CompanyUserId = cu.CompanyUserId,
                  UserId = cu.UserId,
                  FullName = cu.User != null ? cu.User.FullName : string.Empty,
                  Email = cu.User != null ? cu.User.Email : string.Empty,
                  RoleId = cu.RoleId,
                  RoleName = cu.Role != null ? cu.Role.RoleName : string.Empty,
                  JoinedAt = cu.CreatedAt,
                  ProfilePhoto = cu.User != null ? cu.User.UserProfile!.ProfilePhoto : null,

              })
                .ToListAsync();
            return new PagedResult<CompanyTeamMemberDto>(items, total, pageIndex, pageSize);
        }


        public async Task<CompanyDetailDto?> UpdateCompanyLogoAsync(int companyId, IFormFile file, int actorUserId)
        {
            // صلاحيات: Owner أو HR
            var canEdit = await HasCompanyRoleAsync(actorUserId, companyId, "Owner", "HR");
            if (!canEdit)
                throw new UnauthorizedAccessException("You do not have permission to update this company.");

            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return null;

            // تحقق من الامتداد والحجم
            var maxSize = 5 * 1024 * 1024; // 5MB
            if (file.Length > maxSize)
                throw new ArgumentException("File too large (max 5MB).");

            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext) || !allowed.Contains(ext))
                throw new ArgumentException("Only JPG, PNG, WEBP are allowed.");

            // مجلد الحفظ
            var webroot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var folder = Path.Combine(webroot, "uploads", "logos");
            Directory.CreateDirectory(folder);

            // اسم ملف فريد
            var validatedImage = FileContentValidator.Image(await FileContentValidator.ReadAsync(file, maxSize), ext);
            var fileName = $"{Guid.NewGuid():N}.png";
            var fullPath = Path.Combine(folder, fileName);

            // حفظ الملف
            using (var stream = System.IO.File.Create(fullPath))
                await stream.WriteAsync(validatedImage);

            // مسار نسبي يمكن عرضه مباشرة عبر StaticFiles
            var relativeUrl = $"/uploads/logos/{fileName}";

            // تحدیث الحقل
            company.LogoUrl = relativeUrl;
            await _companyRepository.UpdateCompanyAsync(company);

            // رجّع DTO كامل (بما لديك من حقول)
            return new CompanyDetailDto
            {
                CompanyId = company.CompanyId,
                CompanyName = company.CompanyName,
                Industry = company.Industry,
                AddressCity = company.AddressCity,
                AddressState = company.AddressState,
                AddressCountry = company.AddressCountry,
                Email = company.Email,
                Phone = company.Phone,
                Website = company.Website,
                LogoUrl = company.LogoUrl,
                SizeRange = company.SizeRange,
                FoundedYear = company.FoundedYear,
                Description = company.Description,
                JobsCount = 0,
                TeamCount = 0,
                AvgRating = null
            };
        }


        // استرجاع ملف شخصي لمستخدم في شركة مع صلاحيات: Owner / HR أو نفس المستخدم
        public async Task<UserProfileDto?> GetCompanyUserProfileAsync(int companyId, int userId, int actorUserId)
        {
            // Owner / HR أو نفس المستخدم فقط
            var actorIsOwnerOrHr = await HasCompanyRoleAsync(actorUserId, companyId, "Owner", "HR");
            var isSelf = actorUserId == userId;
            if (!actorIsOwnerOrHr && !isSelf)
                throw new UnauthorizedAccessException();

            // تأكد أن المستخدم عضو في هذه الشركة
            var isMember = await _companyUserRepository
                .QueryCompanyUsers(companyId)
                .AnyAsync(cu => cu.UserId == userId);

            if (!isMember) return null;

            return await _userRepository.GetUserProfileDtoAsync(userId);
        }
        private static string? NormalizeOrNull(string? s)
        {
            if (s == null) return null;           // لم تُرسل
            var t = s.Trim();
            return t.Length == 0 ? (string?)null : t;
        }

        private static string? NormalizeWebsite(string? s)
        {
            if (s == null) return null;           // لم تُرسل
            var t = s.Trim();
            if (t.Length == 0) return null;       // تفريغ

            if (!t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !t.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                t = "https://" + t;
            }

            return Uri.TryCreate(t, UriKind.Absolute, out _) ? t
                 : throw new ArgumentException("Invalid website URL.");
        }


        public Task<bool> IsOwnerOfCompanyAsync(int userId, int companyId)
    => _companyRepository.IsOwnerOfCompanyAsync(userId, companyId);

        public Task<int[]> GetOwnedCompanyIdsAsync(int userId)
            => _companyRepository.GetOwnedCompanyIdsAsync(userId);

        public async Task<int?> GetCompanyApplicationsCountAsync(int companyId)
        {
            return await _companyRepository.GetCompanyApplicationsCountAsync(companyId);
        }
        public async Task<CompanyListResponse> GetCompaniesAsync(CompanySearchParams searchParams)
        {
            var (companies, totalCount) = await _companyRepository
                .GetCompaniesWithStatsAsync(searchParams);

            return new CompanyListResponse
            {
                Companies = companies,
                TotalCount = totalCount,
                PageNumber = searchParams.PageNumber,
                PageSize = searchParams.PageSize
            };
        }

        public async Task<CompanyDetailDto?> GetCompanyDetailsAsync(int companyId)
        {
            return await _companyRepository.GetCompanyFullDetailsAsync(companyId);
        }

        public async Task<List<CompanyJobDto>> GetCompanyJobsAsync(int companyId)
        {
            return await _companyRepository.GetCompanyActiveJobsAsync(companyId);
        }

        public async Task<ApiResponse<CompanyReviewDto>> AddReviewAsync(
            int userId,
            CreateReviewDto reviewDto)
        {
            try
            {
                // التحقق من وجود الشركة
                var companyExists = await _companyRepository.GetCompanyByIdAsync(reviewDto.CompanyId);
                if (companyExists == null)
                {
                    return new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "الشركة غير موجودة"
                    };
                }

                // التحقق من عدم وجود تقييم سابق
                var existingReview = await _companyRepository
                    .GetUserReviewForCompanyAsync(userId, reviewDto.CompanyId);

                if (existingReview != null)
                {
                    return new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "لديك تقييم موجود بالفعل لهذه الشركة. يمكنك تعديله."
                    };
                }

                // إنشاء التقييم الجديد
                var review = new CompanyReview
                {
                    CompanyId = reviewDto.CompanyId,
                    UserId = userId,
                    Rating = reviewDto.Rating,
                    ReviewText = reviewDto.ReviewText,
                    CreatedAt = DateTime.UtcNow
                };

                var savedReview = await _companyRepository.AddReviewAsync(review);

                // جلب بيانات المراجعة الكاملة
                var reviewWithUser = await _companyRepository.GetReviewByIdAsync(savedReview.ReviewId);

                return new ApiResponse<CompanyReviewDto>
                {
                    Success = true,
                    Message = "تم إضافة التقييم بنجاح",
                    Data = new CompanyReviewDto
                    {
                        ReviewId = reviewWithUser!.ReviewId,
                        Rating = reviewWithUser.Rating ?? 0,
                        ReviewText = reviewWithUser.ReviewText ?? "",
                        CreatedAt = reviewWithUser.CreatedAt,
                        UserId = userId,
                        UserFullName = reviewWithUser.User.FullName,
                        UserProfilePhoto = reviewWithUser.User.UserProfile?.ProfilePhoto
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء إضافة التقييم للشركة {CompanyId}", reviewDto.CompanyId);
                return new ApiResponse<CompanyReviewDto>
                {
                    Success = false,
                    Message = "حدث خطأ أثناء إضافة التقييم"
                };
            }
        }

        public async Task<ApiResponse<CompanyReviewDto>> UpdateReviewAsync(
            int userId,
            UpdateReviewDto reviewDto)
        {
            try
            {
                var review = await _companyRepository.GetReviewByIdAsync(reviewDto.ReviewId);

                if (review == null)
                {
                    return new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "التقييم غير موجود"
                    };
                }

                if (review.UserId != userId)
                {
                    return new ApiResponse<CompanyReviewDto>
                    {
                        Success = false,
                        Message = "غير مصرح لك بتعديل هذا التقييم"
                    };
                }

                review.Rating = reviewDto.Rating;
                review.ReviewText = reviewDto.ReviewText;

                await _companyRepository.UpdateReviewAsync(review);

                return new ApiResponse<CompanyReviewDto>
                {
                    Success = true,
                    Message = "تم تحديث التقييم بنجاح",
                    Data = new CompanyReviewDto
                    {
                        ReviewId = review.ReviewId,
                        Rating = review.Rating ?? 0,
                        ReviewText = review.ReviewText ?? "",
                        CreatedAt = review.CreatedAt,
                        UserId = userId,
                        UserFullName = review.User.FullName,
                        UserProfilePhoto = review.User.UserProfile?.ProfilePhoto
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء تحديث التقييم {ReviewId}", reviewDto.ReviewId);
                return new ApiResponse<CompanyReviewDto>
                {
                    Success = false,
                    Message = "حدث خطأ أثناء تحديث التقييم"
                };
            }
        }

        public async Task<ApiResponse<bool>> DeleteReviewAsync(int userId, int reviewId)
        {
            try
            {
                var review = await _companyRepository.GetReviewByIdAsync(reviewId);

                if (review == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "التقييم غير موجود"
                    };
                }

                if (review.UserId != userId)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "غير مصرح لك بحذف هذا التقييم"
                    };
                }

                var deleted = await _companyRepository.DeleteReviewAsync(reviewId);

                return new ApiResponse<bool>
                {
                    Success = deleted,
                    Message = deleted ? "تم حذف التقييم بنجاح" : "فشل حذف التقييم",
                    Data = deleted
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء حذف التقييم {ReviewId}", reviewId);
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "حدث خطأ أثناء حذف التقييم"
                };
            }
        }

        public async Task<CompanyDetailDto?> GetCompanyFullDetailsAsync(int companyId)
        {
            return await _companyRepository.GetCompanyFullDetailsAsync(companyId);
        }

        public async Task<List<CompanyJobDto>> GetCompanyActiveJobsAsync(int companyId)
        {
            return await _companyRepository.GetCompanyActiveJobsAsync(companyId);
        }

        public async Task<CompanyRatingStatsDto> GetCompanyRatingStatsAsync(int companyId)
        {
            return await _companyRepository.GetCompanyRatingStatsAsync(companyId);
        }

        public async Task<List<CompanyReviewDto>> GetCompanyReviewsAsync(
            int companyId,
            int pageNumber = 1,
            int pageSize = 10)
        {
            return await _companyRepository.GetCompanyReviewsAsync(companyId, pageNumber, pageSize);
        }

        public async Task<CompanyReviewDto?> GetUserReviewForCompanyAsync(int userId, int companyId)
        {
            var review = await _companyRepository.GetUserReviewForCompanyAsync(userId, companyId);

            if (review == null)
                return null;

            var user = review.User;
            var profile = user?.UserProfile;

            return new CompanyReviewDto
            {
                ReviewId = review.ReviewId,
                Rating = review.Rating ?? 0,
                ReviewText = review.ReviewText ?? string.Empty,
                CreatedAt = review.CreatedAt,
                UserId = review.UserId,
                UserFullName = user?.FullName ?? string.Empty,
                UserProfilePhoto = profile?.ProfilePhoto
            };
        }

        public async Task<decimal> GetCompanyAverageRatingAsync(int companyId)
        {
            return await _companyRepository.GetCompanyAverageRatingAsync(companyId);
        }
    }
}