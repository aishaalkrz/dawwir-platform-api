using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories.Interfaces;
using System.Threading.Tasks;

public class PasswordResetTokenRepository : IPasswordResetTokenRepository
{
    private readonly PlatformJobsContext _context;

    public PasswordResetTokenRepository(PlatformJobsContext context)
    {
        _context = context;
    }

    public async Task<PasswordResetToken?> GetByTokenAsync(string token)
    {
        return await _context.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == token && !t.IsUsed);
    }

    public async Task AddAsync(PasswordResetToken token)
    {
        await _context.PasswordResetTokens.AddAsync(token);
        await _context.SaveChangesAsync(); // ✅ الحفظ تلقائياً بعد الإضافة
    }

    public async Task UpdateAsync(PasswordResetToken token)
    {
        _context.PasswordResetTokens.Update(token);
        await _context.SaveChangesAsync(); // ✅ حفظ التغييرات تلقائياً
    }

    public async Task DeleteAsync(PasswordResetToken token)
    {
        _context.PasswordResetTokens.Remove(token);
        await _context.SaveChangesAsync(); // ✅ الحذف والحفظ مباشرة
    }

    public async Task InvalidateActiveTokensForUserAsync(int userId)
    {
        var now = DateTime.UtcNow;
        var actives = await _context.PasswordResetTokens
            .Where(t => t.UserId == userId && !t.IsUsed && t.ExpiresAt > now)
            .ToListAsync();

        if (actives.Count == 0) return;

        foreach (var t in actives) t.IsUsed = true;
        await _context.SaveChangesAsync();
    }
}
