namespace PlatformJobsApi.Services.Interfaces
{
    public interface ISavedJobsAccessor
    {
        HashSet<int> Get(HttpContext http);
        void Set(HttpContext http, HashSet<int> ids);
        bool Contains(HttpContext http, int jobId);
        void Add(HttpContext http, int jobId);
        void Remove(HttpContext http, int jobId);
    }

}
