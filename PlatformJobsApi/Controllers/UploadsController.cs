using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Files;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UploadsController(ProfileFileStore files, ProfileAccess access) : ControllerBase
{
    [EnableRateLimiting("upload")]
    [HttpPost("resume")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    public async Task<IActionResult> UploadResume(IFormFile file)
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized();
        if (!await access.IsActiveAsync(userId.Value)) return Forbid();
        try
        {
            var reference = await files.SaveResumeAsync(userId.Value, file);
            return Ok(new { path = reference });
        }
        catch (ArgumentException ex) { return BadRequest(new { message = SafeErrors.Message(ex, HttpContext) }); }
    }
}
