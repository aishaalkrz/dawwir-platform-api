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
            return BadRequest(new { error = ex.Message });
        }
    }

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
            return BadRequest(new { message = ex.Message });
        }
    }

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
            return StatusCode(500, ApiResponse<string>.Fail("Something went wrong: " + ex.Message));
        }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            await _authService.ForgotPasswordAsync(request);
            return Ok(new { code = "RESET_SENT", message = "Password reset email sent." });
        }
        catch (Exception ex)
        {
            var msg = ex.Message ?? string.Empty;

            if (msg.Contains("not found", StringComparison.OrdinalIgnoreCase))
                return NotFound(new { code = "EMAIL_NOT_FOUND", message = "Email not found." });

            if (msg.Contains("Invalid email format", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { code = "INVALID_EMAIL", message = "Invalid email format." });

            if (msg.Contains("inactive", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { code = "USER_INACTIVE", message = "User is inactive." });

            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Unexpected server error." });
        }
    }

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
            var msg = ex.Message ?? string.Empty;

            if (msg.Contains("Token invalid or expired", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { code = "TOKEN_INVALID_OR_EXPIRED", message = "Token invalid or expired." });

            if (msg.Contains("User not found", StringComparison.OrdinalIgnoreCase))
                return NotFound(new { code = "USER_NOT_FOUND", message = "User not found." });

            if (msg.Contains("Password must be strong", StringComparison.OrdinalIgnoreCase))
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
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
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
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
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
            if (ex.Message.Contains("sole owner", StringComparison.OrdinalIgnoreCase))
                return BadRequest(ApiResponse<string>.Fail("You are the sole owner of one or more companies. Transfer ownership first."));
            return BadRequest(ApiResponse<string>.Fail(ex.Message));
        }
    }


}