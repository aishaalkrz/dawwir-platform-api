using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Auth.Register;
using PlatformJobsApi.Services.Auth.Interfaces;
using PlatformJobsApi.Services.Auth;

public class AuthService : IAuthService
{

    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ICompanyUserRepository _companyUserRepository;
    private readonly IJwtService _jwtService;

    public AuthService(IUserRepository userRepository, IUserRoleRepository userRoleRepository , ICompanyRepository companyRepository, ICompanyUserRepository companyUserRepository, IJwtService jwtService)
    {
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _companyRepository = companyRepository;
        _companyUserRepository = companyUserRepository;
        _jwtService = jwtService;
    }

    public async Task<bool> RegisterUserAsync(RegisterUserRequest request)
    {
        // ✅ التحقق من صيغة الإيميل
        try
        {
            var addr = new System.Net.Mail.MailAddress(request.Email);
            if (addr.Address != request.Email)
                throw new Exception("Invalid email format.");
        }
        catch
        {
            throw new Exception("Invalid email format.");
        }

        // ✅ يجب أن يكون بريد Gmail
        if (!request.Email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Email must be a Gmail address.");

        // ✅ التحقق من قوة كلمة المرور
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 ||
            !request.Password.Any(char.IsUpper) ||
            !request.Password.Any(char.IsLower) ||
            !request.Password.Any(char.IsDigit) ||
            !request.Password.Any(ch => "!@#$%^&*()_+-=[]{}|;:',.<>/?".Contains(ch)))
        {
            throw new Exception("Password must be at least 8 characters and contain uppercase, lowercase, number, and special character.");
        }

        // ✅ التحقق من الرقم الوطني: أرقام فقط
        if (!request.NationalNumber.All(char.IsDigit))
            throw new Exception("National number must contain digits only.");

        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new Exception("Email already registered.");

        if (await _userRepository.NationalNumberExistsAsync(request.NationalNumber))
            throw new Exception("National number already exists.");


        // ✅ تشفير كلمة المرور
        var passwordHash = HashPassword(request.Password);

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            NationalNumber = request.NationalNumber,
            PasswordHash = HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _userRepository.AddAsync(user);

        // ✅ تعيين الدور "User"
        var role = await _userRoleRepository.GetRoleByNameAsync("User");
        if (role == null)
            throw new Exception("User role not found.");

        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = role.RoleId,
            AssignedAt = DateTime.UtcNow
        };

        await _userRoleRepository.AddUserRoleAsync(userRole);
      

        return true;
    }


    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public async Task<bool> RegisterCompanyWithOwnerAsync(RegisterCompanyRequest request)
    {
        // ✅ تحقق من الإيميل
        var addr = new System.Net.Mail.MailAddress(request.Email);
        if (addr.Address != request.Email || !request.Email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Email must be a valid Gmail address.");

        // ✅ تحقق من كلمة المرور
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 ||
            !request.Password.Any(char.IsUpper) ||
            !request.Password.Any(char.IsLower) ||
            !request.Password.Any(char.IsDigit) ||
            !request.Password.Any(ch => "!@#$%^&*()_+-=[]{}|;:',.<>/?".Contains(ch)))
        {
            throw new Exception("Password must contain uppercase, lowercase, number, and special character.");
        }

        // ✅ تحقق من الرقم الوطني
        if (!request.NationalNumber.All(char.IsDigit))
            throw new Exception("National number must contain digits only.");

        // ✅ تحقق من وجود المستخدم
        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new Exception("Email already registered.");

        if (await _userRepository.NationalNumberExistsAsync(request.NationalNumber))
            throw new Exception("National number already registered.");

        // ✅ تحقق من اسم الشركة والإيميل
        if (await _companyRepository.CompanyNameExistsAsync(request.CompanyName))
            throw new Exception("Company name already exists.");

        if (await _companyRepository.EmailExistsAsync(request.Email))
            throw new Exception("Company email already exists.");

        // ✅ إنشاء المستخدم
        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            NationalNumber = request.NationalNumber,
            PasswordHash = HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
        await _userRepository.AddAsync(user);

        // ✅ تعيين الدور "User"
        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = (await _userRoleRepository.GetRoleByNameAsync("User")).RoleId,
            AssignedAt = DateTime.UtcNow
        };
        await _userRoleRepository.AddUserRoleAsync(userRole);

        // ✅ تحقق من قيمة SizeRange
        var allowedSizes = new[] { "1-10", "11-50", "51-200", "201-500", "501-1000", "1000+", "10000+" };
        if (!allowedSizes.Contains(request.SizeRange))
            throw new Exception("Invalid size range. Allowed values: " + string.Join(", ", allowedSizes));


        // ✅ إنشاء الشركة
        var company = new Company
        {
            CompanyName = request.CompanyName,
            Industry = request.Industry,
            AddressCity = request.City,
            AddressState = request.State,
            AddressCountry = request.Country,
            Website = request.Website,
            Email = request.Email,
            SizeRange = request.SizeRange

        };

        // ✅ بعد الحفظ نحصل على CompanyId
        company = await _companyRepository.AddCompanyAsync(company);

        // ✅ ربط المستخدم كـ "Owner" للشركة
        var ownerRole = await _userRoleRepository.GetRoleByNameAsync("Owner");


        var companyUser = new CompanyUser
        {
            UserId = user.UserId,
            CompanyId = company.CompanyId,
            RoleId = ownerRole.RoleId,
            CreatedAt = DateTime.UtcNow
        };
        await _companyUserRepository.AddUserToCompanyAsync(companyUser);

        return true;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {

        var user = await _userRepository.GetByEmailAsync(request.Email);

        if (user == null || !VerifyPassword(request.Password, user.PasswordHash) || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid email or password.");


        var response = new LoginResponseDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email
        };

        // الأدوار النظامية
        var systemRoles = await _userRoleRepository.GetSystemRolesForUserAsync(user.UserId);

        foreach (var role in systemRoles)
        {
            response.Roles.Add(new RoleDto
            {
                RoleName = role.RoleName,
                RoleScope = role.RoleScope,
                CompanyId = null
            });
        }

        // أدوار الشركات
        var companyRoles = await _companyUserRepository.GetCompanyRolesForUserAsync(user.UserId);
        response.Roles.AddRange(companyRoles);

        // ✅ توليد التوكن
        response.Token = _jwtService.GenerateToken(user.UserId, user.Email, response.Roles);

        return response;
    }



    private bool VerifyPassword(string plainPassword, string hashedPassword)
    {
        using var sha = SHA256.Create();
        var hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(plainPassword));
        var hashString = Convert.ToBase64String(hashBytes);

        return hashString == hashedPassword;
    }


}
