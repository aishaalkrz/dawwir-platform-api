namespace PlatformJobsApi.Helpers
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = null!;
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T data, string? message = null) => new()
        {
            Success = true,
            Message = message ?? "Success",
            Data = data
        };

        public static ApiResponse<T> Fail(string message) => new()
        {
            Success = false,
            Message = message,
            Data = default
        };
    }
}
