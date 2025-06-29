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
        // Check if email exists
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            throw new Exception("Email already registered.");

        // Check if national number exists
        if (await _context.Users.AnyAsync(u => u.NationalNumber == request.NationalNumber))
            throw new Exception("National number already exists.");

        // Hash password
        var passwordHash = HashPassword(request.Password);

        // Create new user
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

        // Assign "User" role (Job Seeker)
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
