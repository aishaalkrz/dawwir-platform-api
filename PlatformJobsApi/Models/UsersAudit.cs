using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class UsersAudit
{
    public int AuditId { get; set; }

    public int? UserId { get; set; }

    public string Action { get; set; } = null!;

    public string? IpAddress { get; set; }

    public string? SessionId { get; set; }

    public DateTime OccurredAt { get; set; }

    public virtual User? User { get; set; }
}
