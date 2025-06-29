using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class CompanyUser
{
    public int CompanyUserId { get; set; }

    public int CompanyId { get; set; }

    public int UserId { get; set; }

    public int RoleId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual Role Role { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
