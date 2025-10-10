using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class Notification
{
    public int NotificationId { get; set; }

    public int UserId { get; set; }

    public string NotificationType { get; set; } = null!;

    public string Message { get; set; } = null!;

    public bool IsRead { get; set; }

    public DateTime SentAt { get; set; }

    public virtual User User { get; set; } = null!;

    public int? ActorUserId { get; set; }           // من قام بالفعل
    public string? ActorName { get; set; }
    public int? JobId { get; set; }
    public string? JobTitle { get; set; }
    public int? OrderId { get; set; }
    public int? CompanyId { get; set; }

}
