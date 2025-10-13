public sealed class RolesBreakdownDto
{
    public int SystemAdmins { get; set; }
    public int SystemUsers { get; set; }
    public int CompanyOwners { get; set; }
    public int CompanyEmployees { get; set; }
}

public sealed class AdminDashboardSummaryDto
{
    public AdminDashboardSummaryDto(int TotalUsers, int ActiveUsers, int SuspendedUsers, int TotalCompanies, int ApprovedCompanies, int PendingCompanies, int SuspendedCompanies, int TotalJobs, int OpenJobs, int ClosedJobs, int TotalOrders, int HiredCount, int RejectedCount, int NewOrdersLast7Days)
    {
        this.TotalUsers = TotalUsers;
        this.ActiveUsers = ActiveUsers;
        this.SuspendedUsers = SuspendedUsers;
        this.TotalCompanies = TotalCompanies;
        this.ApprovedCompanies = ApprovedCompanies;
        this.PendingCompanies = PendingCompanies;
        this.SuspendedCompanies = SuspendedCompanies;
        this.TotalJobs = TotalJobs;
        this.OpenJobs = OpenJobs;
        this.ClosedJobs = ClosedJobs;
        this.TotalOrders = TotalOrders;
        this.HiredCount = HiredCount;
        this.RejectedCount = RejectedCount;
        this.NewOrdersLast7Days = NewOrdersLast7Days;
    }

    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int SuspendedUsers { get; set; }
    public int TotalCompanies { get; set; }
    public int ApprovedCompanies { get; set; }
    public int PendingCompanies { get; set; }
    public int SuspendedCompanies { get; set; }
    public int TotalJobs { get; set; }
    public int OpenJobs { get; set; }
    public int ClosedJobs { get; set; }
    public int TotalOrders { get; set; }
    public int HiredCount { get; set; }
    public int RejectedCount { get; set; }
    public int NewOrdersLast7Days { get; set; }

    // جديد:
    public RolesBreakdownDto? rolesBreakdown { get; set; }
}

public sealed class AdminTopCompanyDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public List<string> Owners { get; set; } = new();
    public int EmployeesCount { get; set; }
    public int OpenJobsCount { get; set; }
}