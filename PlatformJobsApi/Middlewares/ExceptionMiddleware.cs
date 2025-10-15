using PlatformJobsApi.DTOs.Common;
using PlatformJobsApi.Helpers;
using System.Net;
using System.Text.Json;

namespace PlatformJobsApi.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            context.Response.ContentType = "application/json";

            // حالة خاصة: اكتمال الملف الشخصي
            if (ex is ProfileIncompleteException piex)
            {
                context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity; // 422
                var payload = new
                {
                    code = "PROFILE_INCOMPLETE",
                    message = "User profile is incomplete.",
                    missing = piex.Payload.Missing,
                    percentage = piex.Payload.Percent,
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
                return;
            }

            // الحالات العامة كما كانت
            context.Response.StatusCode = ex switch
            {
                UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
                ArgumentException => (int)HttpStatusCode.BadRequest,
                _ => (int)HttpStatusCode.InternalServerError
            };

            var response = ApiResponse<string>.Fail(ex.Message);
            var result = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(result);
        }
    }
}
