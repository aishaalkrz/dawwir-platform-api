using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Auth;
using PlatformJobsApi.Models;

public class AuthService
{
    private readonly PlatformJobsContext _context;

    public AuthService(PlatformJobsContext context)
    {
        _context = context;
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

        // ✅ التحقق من التكرار
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            throw new Exception("Email already registered.");

        if (await _context.Users.AnyAsync(u => u.NationalNumber == request.NationalNumber))
            throw new Exception("National number already exists.");

        // ✅ تشفير كلمة المرور
        var passwordHash = HashPassword(request.Password);

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            NationalNumber = request.NationalNumber,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // ✅ تعيين الدور "User"
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "User");
        if (role == null)
            throw new Exception("User role not found.");

        var userRole = new UserRole
        {
            UserId = user.UserId,
            RoleId = role.RoleId,
            AssignedAt = DateTime.UtcNow
        };

        _context.UserRoles.Add(userRole);
        await _context.SaveChangesAsync();

        return true;
    }


    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}
