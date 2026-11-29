using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Models;

namespace PlatformJobsApi.Data;

public partial class PlatformJobsContext
{
    private void RotateSecurityStamps()
    {
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State == EntityState.Added && entry.Entity.SecurityStamp == Guid.Empty)
                entry.Entity.SecurityStamp = Guid.NewGuid();
            else if (entry.State == EntityState.Modified &&
                (entry.Property(u => u.PasswordHash).IsModified || entry.Property(u => u.IsActive).IsModified))
                entry.Entity.SecurityStamp = Guid.NewGuid();
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RotateSecurityStamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RotateSecurityStamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
