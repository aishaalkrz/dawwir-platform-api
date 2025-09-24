using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;

namespace PlatformJobsApi.Repositories;

public class UserRepository : IUserRepository
{
    private readonly PlatformJobsContext _context;

    public UserRepository(PlatformJobsContext context)
    {
        _context = context;
    }

    public Task<User?> GetByIdAsync(int userId) =>
           _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);

    public Task<User?> GetByEmailAsync(string email) =>
        _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.Users.AnyAsync(u => u.Email == email);
    }

    public async Task<bool> NationalNumberExistsAsync(string nationalNumber)
    {
        return await _context.Users.AnyAsync(u => u.NationalNumber == nationalNumber);
    }

    public async Task AddAsync(User user)
    {
        using var tx = await _context.Database.BeginTransactionAsync();

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        if (user.UserProfile == null)
        {
            user.UserProfile = new UserProfile
            {
                UserId = user.UserId,
                EmploymentStatus = "Not Set",
                CreatedAt = DateTime.UtcNow
            };
        }

        _context.UserProfiles.Add(user.UserProfile);
        await _context.SaveChangesAsync();

        await tx.CommitAsync();
    }

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(); 
    }
}
