using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int JobId { get; set; }

    public int UserId { get; set; }

    public string? ResumePath { get; set; }

    public DateTime SubmittedAt { get; set; }

    public string OrderStatus { get; set; } = null!;

    public virtual Job Job { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
