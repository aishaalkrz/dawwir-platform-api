using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Auth.Register;
using PlatformJobsApi.DTOs.Auth.Forget_Password;
using PlatformJobsApi.DTOs.Auth.Reset_Password;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using PlatformJobsApi.Services.Auth.Interfaces;

namespace PlatformJobsApi.Options
{
    // خيارات توكن إعادة التعيين
    public class PasswordResetOptions
    {
        public int TokenTTLMinutes { get; set; } = 15;
        public string FrontendBaseUrl { get; set; } = "http://localhost:4200";
    }
}

// استثناء مخصص لرموز أخطاء قابلة للاستهلاك من الواجهة
public class AuthException : Exception
{
    public string Code { get; }
    public AuthException(string code, string message) : base(message) => Code = code;
}

public class AuthService : IAuthService
{
    private readonly PlatformJobsContext _db;
    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ICompanyUserRepository _companyUserRepository;
    private readonly IJwtService _jwtService;
    private readonly IEmailService _emailService;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly PlatformJobsApi.Options.PasswordResetOptions _prOptions;

    public AuthService(
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        ICompanyRepository companyRepository,
        ICompanyUserRepository companyUserRepository,
        IJwtService jwtService,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IEmailService emailService,
        IOptions<PlatformJobsApi.Options.PasswordResetOptions> prOptions, PlatformJobsContext db)
    {
        _db = db;
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _companyRepository = companyRepository;
        _companyUserRepository = companyUserRepository;
        _jwtService = jwtService;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _emailService = emailService;
        _prOptions = prOptions.Value;
    }

    // ------------------- Register User -------------------
    public async Task<bool> RegisterUserAsync(RegisterUserRequest request)
    {
        ValidateLength(request.FullName, 255, "Full name", required: true);
        ValidateLength(request.Email, 255, "Email", required: true);
        ValidateLength(request.NationalNumber, 20, "National number", required: true);

        try
        {
            var addr = new MailAddress(request.Email);
            if (addr.Address != request.Email) throw new Exception("Invalid email format.");
        }
        catch { throw new Exception("Invalid email format."); }

        // مثال: تقييد Gmail فقط (ابقه/أزله حسب حاجتك)
        if (!request.Email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Email must be a Gmail address.");

        if (!IsValidPassword(request.Password))
            throw new Exception("Password must be strong (uppercase, lowercase, number, special character).");

        if (!request.NationalNumber.All(char.IsDigit))
            throw new Exception("National number must contain digits only.");

        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new Exception("Email already registered.");
        if (await _userRepository.NationalNumberExistsAsync(request.NationalNumber))
            throw new Exception("National number already exists.");

        var role = await _userRoleRepository.GetRoleByNameAsync("User");
        if (role == null || !string.Equals(role.RoleScope, "System", StringComparison.OrdinalIgnoreCase))
            throw new Exception("User role not found.");

        return await _db.ExecuteAtomicAsync(async () =>
        {
            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                NationalNumber = request.NationalNumber,
                CreatedAt = DateTime.UtcNow,
                IsActive = true,
                PasswordHash = _passwordHasher.HashPassword(null, request.Password)
            };

            await _userRepository.AddAsync(user);

            await _userRoleRepository.AddUserRoleAsync(new UserRole
            {
                UserId = user.UserId,
                RoleId = role.RoleId,
                AssignedAt = DateTime.UtcNow
            });

            return true;
        });
    }

    // ------------------- Register Company + Owner -------------------
    public async Task<bool> RegisterCompanyWithOwnerAsync(RegisterCompanyRequest request)
    {
        ValidateLength(request.FullName, 255, "Full name", required: true);
        ValidateLength(request.Email, 255, "Email", required: true);
        ValidateLength(request.NationalNumber, 20, "National number", required: true);

        try
        {
            var addr = new MailAddress(request.Email);
            if (addr.Address != request.Email) throw new Exception("Invalid email format.");
        }
        catch { throw new Exception("Invalid email format."); }

        if (!IsValidPassword(request.Password))
            throw new Exception("Password must be strong (uppercase, lowercase, number, special character).");

        if (!request.NationalNumber.All(char.IsDigit))
            throw new Exception("National number must contain digits only.");


        if (!request.Email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Email must be a Gmail address.");

        if (await _userRepository.EmailExistsAsync(request.Email))
            throw new Exception("Email already registered.");
        if (await _userRepository.NationalNumberExistsAsync(request.NationalNumber))
            throw new Exception("National number already registered.");
        if (await _companyRepository.CompanyNameExistsAsync(request.CompanyName))
            throw new Exception("Company name already exists.");
        if (await _companyRepository.EmailExistsAsync(request.Email))
            throw new Exception("Company email already exists.");


        ValidateLength(request.CompanyName, 255, "Company name", required: true);
        ValidateLength(request.Industry, 255, "Industry");
        ValidateLength(request.City, 100, "City");
        ValidateLength(request.State, 100, "State");
        ValidateLength(request.Country, 100, "Country");
        ValidateLength(request.Website, 255, "Website");
        var allowedSizes = new[] { "1-10", "11-50", "51-200", "201-500", "501-1000", "1000+", "10000+" };
        if (!allowedSizes.Contains(request.SizeRange)) throw new Exception("Invalid size range.");
        var userRole = await _userRoleRepository.GetRoleByNameAsync("User");
        var ownerRole = await _userRoleRepository.GetRoleByNameAsync("Owner");
        if (userRole == null || !string.Equals(userRole.RoleScope, "System", StringComparison.OrdinalIgnoreCase))
            throw new Exception("User role not found.");
        if (ownerRole == null || !string.Equals(ownerRole.RoleScope, "Company", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Owner role not found.");

        return await _db.ExecuteAtomicAsync(async () =>
        {
            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                NationalNumber = request.NationalNumber,
                CreatedAt = DateTime.UtcNow,
                IsActive = true,
                PasswordHash = _passwordHasher.HashPassword(null, request.Password)
            };
            await _userRepository.AddAsync(user);

            await _userRoleRepository.AddUserRoleAsync(new UserRole
            {
                UserId = user.UserId,
                RoleId = userRole.RoleId,
                AssignedAt = DateTime.UtcNow
            });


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
            company = await _companyRepository.AddCompanyAsync(company);

            await _companyUserRepository.AddUserToCompanyAsync(new CompanyUser
            {
                UserId = user.UserId,
                CompanyId = company.CompanyId,
                RoleId = ownerRole.RoleId,
                CreatedAt = DateTime.UtcNow
            });

            return true;
        });
    }

    // ------------------- Login (تحقق IsActive قبل إصدار التوكن) -------------------
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        // لا يوجد HasQueryFilter، لذا GetByEmailAsync كافٍ هنا
        var user = await _userRepository.GetByEmailAsync(request.Email);
        // رسالة عامة لأسباب أمنية
        if (user == null)
            throw new UnauthorizedAccessException("Invalid email or password.");

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Invalid email or password.");

        // بعد نجاح كلمة المرور، امنع إصدار التوكن لو الحساب مُعطّل
        if (!user.IsActive)
            throw new AuthException("ACCOUNT_INACTIVE", "Your account is inactive. Reactivate to continue.");

        var response = new LoginResponseDto
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email
        };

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

        var companyRoles = await _companyUserRepository.GetCompanyRolesForUserAsync(user.UserId);
        response.Roles.AddRange(companyRoles.Where(r => string.Equals(r.RoleScope, "Company", StringComparison.OrdinalIgnoreCase)));

        response.Token = _jwtService.GenerateToken(user.UserId, user.Email, response.Roles, user.SecurityStamp);
        return response;
    }

    // ------------------- Forgot Password (يرفض الحسابات المعطّلة) -------------------
    public async Task<bool> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        if (_db.Database.CurrentTransaction != null)
            throw new InvalidOperationException("Password recovery delivery requires an independent transaction boundary.");
        var email = (request.Email ?? string.Empty).Trim();

        try
        {
            var addr = new MailAddress(email);
            if (!string.Equals(addr.Address, email, StringComparison.Ordinal))
                throw new Exception("Invalid email format.");
        }
        catch
        {
            throw new Exception("Invalid email format.");
        }

        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null) throw new Exception("Email not found.");
        if (!user.IsActive) throw new AuthException("ACCOUNT_INACTIVE", "User is inactive.");

        // إبطال أي توكنات فعّالة سابقة لهذا المستخدم (اختياري لكنه مستحسن)


        // 1) أنشئ توكن URL-safe
        byte[] tokenBytes = RandomNumberGenerator.GetBytes(32); // 256-bit
        string token = WebEncoders.Base64UrlEncode(tokenBytes);

        // 2) خزّن SHA-256 HEX في DB بدلاً من التوكن الخام
        string tokenHash = ComputeSha256Hex(token);

        var resetToken = new PasswordResetToken
        {
            UserId = user.UserId,
            Token = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_prOptions.TokenTTLMinutes),
            IsUsed = false
        };
        await _db.ExecuteAtomicAsync(async () =>
        {
            await _passwordResetTokenRepository.InvalidateActiveTokensForUserAsync(user.UserId);
            await _passwordResetTokenRepository.AddAsync(resetToken);
            return true;
        });

        var resetLink = $"{_prOptions.FrontendBaseUrl}/reset-password?token={token}";
        var subject = "إعادة تعيين كلمة المرور";
        var body = $@"مرحباً {user.FullName},
لقد طلبت إعادة تعيين كلمة المرور لحسابك على منصة دوّر.
هذا الرابط صالح لمدة {_prOptions.TokenTTLMinutes} دقيقة:
{resetLink}

إذا لم تطلب ذلك، يمكنك تجاهل هذه الرسالة.";

        await _emailService.SendEmailAsync(user.Email, subject, body);
        return true;
    }

    // ------------------- Reset Password -------------------
    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
    {
        if (!IsValidPassword(request.NewPassword))
            throw new Exception("Password must be strong (uppercase, lowercase, number, special character).");

        string tokenHash = ComputeSha256Hex(request.Token);
        return await _db.ExecuteAtomicAsync(async () =>
        {
            var token = await _db.PasswordResetTokens.AsNoTracking()
                .Where(t => t.Token == tokenHash && !t.IsUsed && t.ExpiresAt > DateTime.UtcNow)
                .Select(t => new { t.Id, t.UserId, t.ExpiresAt }).SingleOrDefaultAsync();
            if (token == null) throw new Exception("Token invalid or expired.");
            // SQL rechecks the predicate under its update lock; exactly one request can claim it.
            var consumed = await _db.PasswordResetTokens
                .Where(t => t.Id == token.Id && !t.IsUsed && t.ExpiresAt > DateTime.UtcNow)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsUsed, true));
            if (consumed != 1 || token.ExpiresAt <= DateTime.UtcNow) throw new Exception("Token invalid or expired.");
            var user = await _userRepository.GetByIdAsync(token.UserId);
            if (user == null) throw new Exception("User not found.");
            user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
            // DW-5.4 rotates the security stamp in this same SaveChanges/transaction.
            await _db.SaveChangesAsync();
            return true;
        });
    }

    // ------------------- Helpers -------------------
    private static void ValidateLength(string? value, int maximum, string field, bool required = false)
    {
        if ((required && string.IsNullOrWhiteSpace(value)) || value?.Length > maximum)
            throw new ArgumentException($"Invalid {field}.");
    }

    private bool IsValidPassword(string password)
    {
        return !string.IsNullOrWhiteSpace(password) &&
               password.Length >= 8 &&
               password.Any(char.IsUpper) &&
               password.Any(char.IsLower) &&
               password.Any(char.IsDigit) &&
               password.Any(ch => "!@#$%^&*()_+-=[]{}|;:',.<>/?".Contains(ch));
    }

    private static string ComputeSha256Hex(string input)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }



    public async Task<bool> DeactivateMyAccountAsync(int currentUserId, string? reason = null)
    {
        return await _db.ExecuteAtomicAsync(async () =>
        {
            var user = await _userRepository.GetByIdAsync(currentUserId);
            if (user == null) throw new Exception("User not found.");
            if (!user.IsActive) return true; // already inactive

            user.IsActive = false;
            user.DeactivatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            // أبطل رموز إعادة التعيين الفعّالة إن وجدت
            await _passwordResetTokenRepository.InvalidateActiveTokensForUserAsync(currentUserId);

            // سجل تدقيق (اختياري)
            await _userRepository.AddAuditAsync(new UsersAudit
            {
                UserId = currentUserId,
                Action = "Deactivate Account",
                IpAddress = null,
                SessionId = null,
                OccurredAt = DateTime.UtcNow
            });

            return true;
        });
    }

    public async Task<bool> ReactivateMyAccountAsync(int currentUserId)
    {
        var user = await _userRepository.GetByIdAsync(currentUserId);
        if (user == null) throw new Exception("User not found.");
        if (user.IsActive) return true;

        // Inactive JWTs are rejected; this route cannot undo administrator suspension.
        // All inactive accounts require the existing administrator activation operation.
        throw new AuthException("ADMIN_REACTIVATION_REQUIRED", "Administrator reactivation is required.");
    }


    public async Task<bool> DeleteMyAccountAsync(int currentUserId, string? reason = null)
    {
        return await _db.ExecuteAtomicAsync(async () =>
        {
            var user = await _userRepository.GetByIdAsync(currentUserId);
            if (user == null) return true;
            var criticalCompanies = await _companyUserRepository.GetCompaniesWhereUserIsSoleOwnerAsync(currentUserId);
            if (criticalCompanies.Any())
                throw new Exception("You are the sole owner of one or more companies. Transfer ownership first.");
            await _passwordResetTokenRepository.InvalidateActiveTokensForUserAsync(currentUserId);
            await _userRepository.HardDeleteAsync(currentUserId, currentUserId, reason);
            return true;
        });
    }
}
