using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class CompanyReview
{
    public int ReviewId { get; set; }

    public int CompanyId { get; set; }

    public int UserId { get; set; }

    public int? Rating { get; set; }

    public string? ReviewText { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
