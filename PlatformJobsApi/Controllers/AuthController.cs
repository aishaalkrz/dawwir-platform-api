using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using PlatformJobsApi.Middlewares;
using System.Diagnostics;
using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformJobsApi.DTOs.Auth.Delete;
using PlatformJobsApi.DTOs.Auth.Forget_Password;
using PlatformJobsApi.DTOs.Auth.Login;
using PlatformJobsApi.DTOs.Auth.Register;
using PlatformJobsApi.DTOs.Auth.Reset_Password;
using PlatformJobsApi.Helpers;
using PlatformJobsApi.Services.Auth.Interfaces;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService ){
        _authService = authService;
    }

    [EnableRateLimiting("registration")]
    [HttpPost("register-user")]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterUserRequest request)
    {
        try
        {
            await _authService.RegisterUserAsync(request);
            return Ok(new { message = "User registered successfully." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = SafeErrors.Message(ex, HttpContext) });
        }
    }

    [EnableRateLimiting("registration")]
    [HttpPost("register-company")]
    public async Task<IActionResult> RegisterCompany([FromBody] RegisterCompanyRequest request)
    {
        try
        {
            var result = await _authService.RegisterCompanyWithOwnerAsync(request);
            return result ? Ok("Company registered successfully.") : BadRequest("Registration failed.");
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = SafeErrors.Message(ex, HttpContext) });
        }
    }

    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        try
        {
            var result = await _authService.LoginAsync(request);
            return Ok(ApiResponse<LoginResponseDto>.Ok(result));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(ApiResponse<string>.Fail("Invalid email or password."));
        }
        catch (Exception ex)
        {
            SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("SafeErrors"), ex, HttpContext);
            return StatusCode(500, ApiResponse<string>.Fail("Unexpected server error."));
        }
    }

    [EnableRateLimiting("recovery")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 255 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            return BadRequest(new { code = "INVALID_EMAIL", message = "Invalid email format." });

        var settings = HttpContext.RequestServices.GetRequiredService<IOptions<SecurityRateLimitOptions>>().Value;
        var started = Stopwatch.GetTimestamp();
        var minimum = settings.RecoveryMinimumMilliseconds + RandomNumberGenerator.GetInt32(settings.RecoveryJitterMilliseconds + 1);
        try
        {
            await _authService.ForgotPasswordAsync(request);
        }
        catch (Exception ex)
        {
            SafeErrors.Log(HttpContext.RequestServices.GetRequiredService<ILogger<AuthController>>(), ex, HttpContext);
        }
        finally
        {
            var remaining = TimeSpan.FromMilliseconds(minimum) - Stopwatch.GetElapsedTime(started);
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining, HttpContext.RequestAborted);
        }
        return Ok(new { code = "RESET_SENT", message = "If the account is eligible, a password reset email will be sent." });
    }

    [EnableRateLimiting("reset")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            await _authService.ResetPasswordAsync(request);
            return Ok(new { code = "RESET_OK", message = "Password reset successfully." });
        }
        catch (Exception ex)
        {
            var msg = SafeErrors.Message(ex, HttpContext) ?? string.Empty;

            if (msg == "Token invalid or expired.")
                return BadRequest(new { code = "TOKEN_INVALID_OR_EXPIRED", message = "Token invalid or expired." });

            if (msg == "User not found.")
                return NotFound(new { code = "USER_NOT_FOUND", message = "User not found." });

            if (msg == "Password must be strong (uppercase, lowercase, number, special character).")
                return BadRequest(new { code = "WEAK_PASSWORD", message = "Password must be strong." });

            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Unexpected server error." });
        }
    }

    [Authorize]
    [HttpPost("deactivate")]
    public async Task<IActionResult> Deactivate([FromBody] DeactivateAccountRequest? request)
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized(ApiResponse<string>.Fail("UNAUTHORIZED"));

        try
        {
            await _authService.DeactivateMyAccountAsync(userId.Value, request?.Reason);
            return Ok(ApiResponse<string>.Ok("Account deactivated."));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
        }
    }

    [Authorize]
    [HttpPost("reactivate")]
    public async Task<IActionResult> Reactivate()
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized(ApiResponse<string>.Fail("UNAUTHORIZED"));

        try
        {
            await _authService.ReactivateMyAccountAsync(userId.Value);
            return Ok(ApiResponse<string>.Ok("Account reactivated."));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
        }
    }

    [Authorize]
    [HttpDelete("delete-account")]
    public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest? request)
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized(ApiResponse<string>.Fail("UNAUTHORIZED"));

        try
        {
            await _authService.DeleteMyAccountAsync(userId.Value, request?.Reason);
            return Ok(ApiResponse<string>.Ok("Account deleted."));
        }
        catch (Exception ex)
        {
            // حالة المالك الوحيد لشركة
            if (SafeErrors.Message(ex, HttpContext) == "You are the sole owner of one or more companies. Transfer ownership first.")
                return BadRequest(ApiResponse<string>.Fail("You are the sole owner of one or more companies. Transfer ownership first."));
            return BadRequest(ApiResponse<string>.Fail(SafeErrors.Message(ex, HttpContext)));
        }
    }


}