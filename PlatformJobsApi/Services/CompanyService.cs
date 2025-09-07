using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.DTOs.Auth.Login; // لاستخدام RoleDto في التحقق
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly ICompanyUserRepository _companyUserRepository;
        private readonly IUserRoleRepository _userRoleRepository;

        // القيم المسموحة لحجم الشركة (مطابقة لقيود قاعدة البيانات)
        private static readonly HashSet<string> AllowedSizeRanges = new(StringComparer.OrdinalIgnoreCase)
        {
            "1-10","11-50","51-200","201-500","501-1000","1000+","10000+"
        };

        public CompanyService(
            ICompanyRepository companyRepository,
            ICompanyUserRepository companyUserRepository,
            IUserRoleRepository userRoleRepository)
        {
            _companyRepository = companyRepository;
            _companyUserRepository = companyUserRepository;
            _userRoleRepository = userRoleRepository;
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

            // إن رغبت بإرجاع إحصاءات حقيقية: استدعِ GetCompanyStatsAsync هنا.
            // var (jobsCount, teamCount, avgRating) = await _companyRepository.GetCompanyStatsAsync(companyId);

            return new CompanyDetailDto
            {
                CompanyId = company.CompanyId,
                CompanyName = company.CompanyName,
                Industry = company.Industry,
                AddressCity = company.AddressCity,
                AddressState = company.AddressState,
                AddressCountry = company.AddressCountry,
                Email = company.Email,
                Website = company.Website,
                Phone = company.Phone,
                SizeRange = company.SizeRange,
                FoundedYear = company.FoundedYear,
                Description = company.Description,
                JobsCount = 0,   // ضع القيم الحقيقية إذا فعّلت الإحصاءات
                TeamCount = 0,
                AvgRating = null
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

        public async Task<CompanyDetailDto> CreateCompanyAsync(CreateCompanyRequestDto dto, int ownerUserId)
        {
            // التحقق من صحة SizeRange
            if (string.IsNullOrWhiteSpace(dto.SizeRange) || !AllowedSizeRanges.Contains(dto.SizeRange))
                throw new ArgumentException("Invalid size range.");

            // تحقق من uniqueness
            if (await _companyRepository.CompanyNameExistsAsync(dto.CompanyName))
                throw new InvalidOperationException("Company name already exists.");
            if (await _companyRepository.EmailExistsAsync(dto.Email))
                throw new InvalidOperationException("Company email already exists.");

            var company = new Company
            {
                CompanyName = dto.CompanyName.Trim(),
                Industry = dto.Industry,
                AddressCity = dto.AddressCity,
                AddressState = dto.AddressState,
                AddressCountry = dto.AddressCountry,
                Email = dto.Email.Trim(),
                SizeRange = dto.SizeRange
            };

            company = await _companyRepository.AddCompanyAsync(company);

            // ربط المؤسِّس كـ Owner
            var ownerRole = await _userRoleRepository.GetRoleByNameAsync("Owner");
            if (ownerRole == null)
                throw new InvalidOperationException("Owner role not found.");

            await _companyUserRepository.AddUserToCompanyAsync(new CompanyUser
            {
                UserId = ownerUserId,
                CompanyId = company.CompanyId,
                RoleId = ownerRole.RoleId,
                CreatedAt = DateTime.UtcNow
            });

            return new CompanyDetailDto
            {
                CompanyId = company.CompanyId,
                CompanyName = company.CompanyName,
                Email = company.Email,
                Industry = company.Industry,
                AddressCity = company.AddressCity,
                SizeRange = company.SizeRange
            };
        }

        public async Task<CompanyDetailDto?> UpdateCompanyAsync(int companyId, UpdateCompanyDto dto, int actorUserId)
        {
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return null;

            // صلاحيات: Owner أو HR
            var canEdit = await HasCompanyRoleAsync(actorUserId, companyId, "Owner", "HR");
            if (!canEdit)
                throw new UnauthorizedAccessException("You do not have permission to update this company.");

            // (اختياري) التحقق من صحة SizeRange عند السماح بتعديله
            if (!string.IsNullOrWhiteSpace(dto.SizeRange) && !AllowedSizeRanges.Contains(dto.SizeRange))
                throw new ArgumentException("Invalid size range.");

            company.Industry = dto.Industry ?? company.Industry;
            company.AddressCity = dto.AddressCity ?? company.AddressCity;
            company.AddressState = dto.AddressState ?? company.AddressState;
            company.AddressCountry = dto.AddressCountry ?? company.AddressCountry;
            company.Phone = dto.Phone ?? company.Phone;
            company.Website = dto.Website ?? company.Website;
            company.LogoUrl = dto.LogoUrl ?? company.LogoUrl;
            company.SizeRange = dto.SizeRange ?? company.SizeRange;
            company.FoundedYear = dto.FoundedYear ?? company.FoundedYear;
            company.Description = dto.Description ?? company.Description;

            await _companyRepository.UpdateCompanyAsync(company);

            return new CompanyDetailDto
            {
                CompanyId = company.CompanyId,
                CompanyName = company.CompanyName,
                Email = company.Email,
                Industry = company.Industry,
                AddressCity = company.AddressCity,
                SizeRange = company.SizeRange
            };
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
           //  Owner فقط
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");
            if (!isOwner)
                throw new UnauthorizedAccessException("Only the owner can add team members.");

            //  تأكد أن الشركة موجودة → 404 لاحقًا في الكنترولر
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return false;

            //  جلب الدور والتحقق من نطاقه (Company)
            var role = await _userRoleRepository.GetRoleByIdAsync(dto.RoleId);
            if (role == null)
                throw new InvalidOperationException("Role not found.");

            if (!string.Equals(role.RoleScope, "Company", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Role must be a Company-scoped role (e.g., HR or Recruiter).");

            // (اختياري) يمكنك منع التكرار إن أردت بفحص مسبق في Repository
            await _companyUserRepository.AddUserToCompanyAsync(new CompanyUser
            {
                CompanyId = companyId,
                UserId = dto.UserId,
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
                JoinedAt = cu.CreatedAt
            });
        }
        public async Task<bool> RemoveCompanyUserAsync(int companyId, int companyUserId, int actorUserId)
        {
            // Owner فقط
            var isOwner = await HasCompanyRoleAsync(actorUserId, companyId, "Owner");
            if (!isOwner)
                throw new UnauthorizedAccessException("Only the owner can remove team members.");

            // تأكد الشركة موجودة (اختياري لو أردت 404 للشركة نفسها)
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return false; // سيترجم لاحقًا إلى 404 في الكنترولر

            // (اختياري) منع حذف المالك الوحيد للشركة
            // ممكن تجيب CompanyUsers وتتحقق إذا كان الهدف Owner الوحيد

            return await _companyUserRepository.RemoveUserFromCompanyAsync(companyId, companyUserId);
        }




    }
}
    