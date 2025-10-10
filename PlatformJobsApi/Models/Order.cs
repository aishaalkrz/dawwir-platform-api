using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Order
{
    public int OrderId { get; set; }
    public int JobId { get; set; }
    public int UserId { get; set; }
    public int CompanyId { get; set; }
    public string? ResumePath { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public string OrderStatus { get; set; } = null!;

    // ------- الحقول الجديدة -------

    public string? CoverLetter { get; set; }
    public DateTimeOffset? InterviewAt { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset? HiredAt { get; set; }
    public int? HiredForJobId { get; set; }
    public virtual Job? HiredForJob { get; set; }
    public virtual Job Job { get; set; } = null!;
    public virtual User User { get; set; } = null!;

}

