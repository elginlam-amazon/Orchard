using NHibernate.Cfg.Loquacious;
using Orchard.Data;
using Orchard.Environment.Configuration;
using Orchard.Environment.Extensions;

namespace SysCache.Services
{
    [OrchardSuppressDependency("Orchard.Data.DefaultDatabaseCacheConfiguration")]
    public class SysCacheDatabaseCacheConfiguration : IDatabaseCacheConfiguration
    {
        private readonly ShellSettings _shellSettings;

        public SysCacheDatabaseCacheConfiguration(ShellSettings shellSettings)
        {
            _shellSettings = shellSettings;
        }

        public void Configure(CacheConfigurationProperties cache)
        {
            // The ASP.NET cache based provider (SysCache2) is replaced by the provider based on Microsoft.Extensions.Caching.Memory.
            cache.Provider<NHibernate.Caches.CoreMemoryCache.CoreMemoryCacheProvider>();
            cache.UseQueryCache = true;
            cache.RegionsPrefix = _shellSettings.Name;
        }
    }
}