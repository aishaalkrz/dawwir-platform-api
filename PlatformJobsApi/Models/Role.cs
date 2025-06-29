using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Role
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = null!;

    public string RoleScope { get; set; } = null!;

    public virtual ICollection<CompanyUser> CompanyUsers { get; set; } = new List<CompanyUser>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
