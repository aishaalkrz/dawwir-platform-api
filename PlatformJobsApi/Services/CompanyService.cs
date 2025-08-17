using PlatformJobsApi.DTOs.Companies;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Interfaces;

namespace PlatformJobsApi.Services
{
    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepository;

        public CompanyService(ICompanyRepository companyRepository)
        {
            _companyRepository = companyRepository;
        }

        public async Task<CompanyDetailDto?> GetCompanyByIdAsync(int companyId)
        {
            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return null;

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
                JobsCount = 0,   // TODO: من الـ JobRepo
                TeamCount = 0,   // TODO: من الـ UserCompanyRepo
                AvgRating = null // TODO: Placeholder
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
            // تحقق من uniqueness
            if (await _companyRepository.CompanyNameExistsAsync(dto.CompanyName))
                throw new InvalidOperationException("Company name already exists.");
            if (await _companyRepository.EmailExistsAsync(dto.Email))
                throw new InvalidOperationException("Company email already exists.");

            var company = new Company
            {
                CompanyName = dto.CompanyName,
                Industry = dto.Industry,
                AddressCity = dto.AddressCity,
                AddressState = dto.AddressState,
                AddressCountry = dto.AddressCountry,
                Email = dto.Email,
                SizeRange = dto.SizeRange,
            };

            company = await _companyRepository.AddCompanyAsync(company);

            // TODO: أضف المالك في UserCompanyRolesRepository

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

            // تحقق الصلاحية: هل actorUserId له دور Owner/HR؟
            // TODO: Role check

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
            // تحقق من صلاحية Owner
            // TODO: Role check

            return await _companyRepository.DeleteCompanyAsync(companyId);
        }

        public async Task<bool> ChangeCompanyNameAsync(int companyId, ChangeCompanyNameDto dto, int actorUserId)
        {
            // TODO: role check (Owner only)

            if (string.IsNullOrWhiteSpace(dto.CompanyName))
                throw new ArgumentException("Company name must not be empty.");

            // الاسم موجود؟ (مستخدم من شركة أخرى)
            if (await _companyRepository.CompanyNameExistsAsync(dto.CompanyName))
                throw new InvalidOperationException("Company name already exists.");

            var company = await _companyRepository.GetCompanyByIdAsync(companyId);
            if (company == null) return false;

            company.CompanyName = dto.CompanyName.Trim();
            await _companyRepository.UpdateCompanyAsync(company);
            return true;
        }


        public async Task<bool> AddCompanyUserAsync(int companyId, AddCompanyUserDto dto, int actorUserId)
        {
            // تحقق الصلاحيات
            // TODO: Role check

            // TODO: اربط مع UserCompanyRepository
            return true;
        }
    }
}
