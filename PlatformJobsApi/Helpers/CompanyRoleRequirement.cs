using Microsoft.AspNetCore.Authorization;

namespace PlatformJobsApi.Auth;

public sealed class CompanyRoleRequirement : IAuthorizationRequirement
{
    public CompanyRoleRequirement(string[] allowedRoles, string routeKey = "companyId")
    {
        AllowedRoles = allowedRoles ?? Array.Empty<string>();
        RouteKey = string.IsNullOrWhiteSpace(routeKey) ? "companyId" : routeKey;
    }

    /// <summary>الأدوار المسموح لها ضمن نطاق الشركة (Owner/Recruiter/HR مثلاً).</summary>
    public string[] AllowedRoles { get; }

    /// <summary>اسم معامل الراوت الذي يحمل معرّف الشركة (companyId افتراضيًا).</summary>
    public string RouteKey { get; }
}
