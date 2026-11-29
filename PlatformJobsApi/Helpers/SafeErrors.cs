using Microsoft.AspNetCore.Routing;

namespace PlatformJobsApi.Helpers;

public static class SafeErrors
{
    // Exact constants only: never return exception text containing input or infrastructure details.
    private static readonly HashSet<string> ValidationMessages = new(StringComparer.Ordinal)
    {
        "ALREADY_APPLIED",
        "Administrator reactivation is required.",
        "CANNOT_APPLY_TO_OWN_COMPANY",
        "Cannot remove the only owner of the company.",
        "Company email already exists.",
        "Company name already exists.",
        "Company name must not be empty.",
        "Current company membership required.",
        "Decoded image too large.",
        "Deletion reason is too long.",
        "Email already registered.",
        "Email must be a Gmail address.",
        "File too large (max 5MB).",
        "File too large.",
        "FoundedYear is out of range.",
        "Hired job not found or belongs to another company.",
        "Hired job not found.",
        "Invalid City.",
        "Invalid Company name.",
        "Invalid Country.",
        "Invalid Email.",
        "Invalid Full name.",
        "Invalid Industry.",
        "Invalid National number.",
        "Invalid State.",
        "Invalid Website.",
        "Invalid email format.",
        "Invalid email or password.",
        "Invalid file location.",
        "Invalid file size.",
        "Invalid image content.",
        "Invalid or unowned resume identifier.",
        "Invalid or unowned resume identifier. Upload a new resume first.",
        "Invalid or unsupported image content.",
        "Invalid size range.",
        "Invalid website URL.",
        "Invalid, encrypted, active or unsupported resume content.",
        "JOB_NOT_FOUND",
        "Job not found.",
        "Linked upload directories are not allowed.",
        "Linked upload files are not allowed.",
        "Mismatched job ID.",
        "National number already exists.",
        "National number already registered.",
        "National number must contain digits only.",
        "Not allowed to change job status for this company.",
        "Not allowed to create jobs for this company.",
        "Not allowed to delete jobs for this company.",
        "Not allowed to update jobs for this company.",
        "Only JPG, PNG, WEBP are allowed.",
        "Only PDF and DOCX resumes are allowed.",
        "Only PNG, JPEG and WebP images are allowed.",
        "Only an Owner can assign the Owner role.",
        "Only the owner can add team members.",
        "Only the owner can change the company name.",
        "Only the owner can delete the company.",
        "Only the owner can remove team members.",
        "Password must be strong (uppercase, lowercase, number, special character).",
        "Role must be a Company-scoped role (e.g., HR or Recruiter).",
        "Role must be a Company-scoped role.",
        "Role not found.",
        "SizeRange must not be empty.",
        "Token invalid or expired.",
        "User is already a member of this company.",
        "User not found.",
        "User with given email was not found.",
        "You are the sole owner of one or more companies. Transfer ownership first.",
        "You cannot demote yourself as the only owner.",
        "You cannot remove yourself.",
        "You do not have permission to update team roles.",
        "You do not have permission to update this company.",
        "You must provide either Email or UserId.",
    };

    public static string Message(Exception exception, HttpContext context)
    {
        Log(context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), exception, context);
        return ValidationMessages.Contains(exception.Message) ? exception.Message : "Unexpected server error.";
    }

    public static void Log(ILogger logger, Exception exception, HttpContext? context = null)
    {
        // Exception messages/objects, query strings, headers, body and concrete paths can contain secrets/PII.
        logger.LogError("Request failure {ExceptionType}; source {SourceType}.{SourceMethod}; trace {TraceId}; route {Route}",
            exception.GetType().FullName, exception.TargetSite?.DeclaringType?.FullName,
            exception.TargetSite?.Name, context?.TraceIdentifier,
            (context?.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText);
    }
}
