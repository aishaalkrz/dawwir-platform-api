using PlatformJobsApi.Services.Interfaces;
using System.Text.Json;

namespace PlatformJobsApi.Services
{
    public class SavedJobsCookieAccessor : ISavedJobsAccessor
    {
        private const string CookieName = "saved_jobs";
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        public HashSet<int> Get(HttpContext http)
        {
            if (!http.Request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrWhiteSpace(raw))
                return new HashSet<int>();
            try { return JsonSerializer.Deserialize<HashSet<int>>(raw, JsonOpts) ?? new HashSet<int>(); }
            catch { return new HashSet<int>(); }
        }

        public void Set(HttpContext http, HashSet<int> ids)
        {
            var json = JsonSerializer.Serialize(ids, JsonOpts);
            http.Response.Cookies.Append(CookieName, json, new CookieOptions
            {
                HttpOnly = false,   // خليها false لو بدك تقراها من الفرونت، أو true لو فقط للسيرفر
                Secure = true,    // true لو https
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(60)
            });
        }

        public bool Contains(HttpContext http, int jobId) => Get(http).Contains(jobId);
        public void Add(HttpContext http, int jobId) { var s = Get(http); s.Add(jobId); Set(http, s); }
        public void Remove(HttpContext http, int jobId) { var s = Get(http); s.Remove(jobId); Set(http, s); }
    }
}
