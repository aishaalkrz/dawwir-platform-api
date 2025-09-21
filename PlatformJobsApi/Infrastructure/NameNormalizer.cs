using System.Text.RegularExpressions;

namespace PlatformJobsApi.Infrastructure
{
    public static class NameNormalizer
    {
   
        public static string Canon(string? s)
        {
            s ??= string.Empty;
            s = s.Trim();
            // استبدال أي مسافات متعددة بمسافة واحدة
            s = Regex.Replace(s, @"\s+", " ");
            return s;
        }
    }
}
