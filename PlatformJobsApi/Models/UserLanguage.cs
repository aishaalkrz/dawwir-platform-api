using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class UserLanguage
{
    public int UserId { get; set; }

    public string Language { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
