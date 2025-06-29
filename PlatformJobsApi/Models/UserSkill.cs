using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class UserSkill
{
    public int UserId { get; set; }

    public int SkillId { get; set; }

    public int Proficiency { get; set; }

    public int YearsExperience { get; set; }

    public virtual Skill Skill { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
