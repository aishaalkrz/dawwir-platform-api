using System;
using System.Collections.Generic;

namespace PlatformJobsApi.Models;

public partial class JobSkill
{
    public int JobId { get; set; }

    public int SkillId { get; set; }

    public int RequiredProficiency { get; set; }

    public bool IsMandatory { get; set; }

    public virtual Job Job { get; set; } = null!;

    public virtual Skill Skill { get; set; } = null!;
}
