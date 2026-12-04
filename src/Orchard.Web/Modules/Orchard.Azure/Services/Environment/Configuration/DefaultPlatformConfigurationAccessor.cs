using Orchard.Environment.Configuration;
namespace Orchard.Azure.Services.Environment.Configuration
{

    /// <summary>
    /// Provides a default <c>IPlatformConfigurationAccessor</c> implementation that reads configuration settings
    /// from app settings and connection strings.
    /// </summary>
    /// <remarks>
    /// Settings are read first from the app settings (the "AppSettings" configuration section, which includes the
    /// Microsoft Azure App Service app settings exposed as environment variables). If the setting is not found there
    /// then connection strings (the "ConnectionStrings" configuration section or Azure App Service connection strings) is
    /// checked. Both the tenant-specific name and the tenant-neutral name are checked within each configuration source
    /// before proceeding to the next one.
    /// </remarks>
    public class DefaultPlatformConfigurationAccessor : IPlatformConfigurationAccessor
    {

        public string GetSetting(string name, string tenant, string namePrefix = null)
        {
            var tenantName = string.Format("{0}:{1}{2}", tenant, namePrefix, name);
            var fallbackName = string.Format("{0}{1}", namePrefix, name);

            var cloudConfigurationValue = OrchardConfiguration.GetAppSetting(tenantName) ?? OrchardConfiguration.GetAppSetting(fallbackName);
            if (!string.IsNullOrEmpty(cloudConfigurationValue))
                return cloudConfigurationValue;

            var connectionStringValue = OrchardConfiguration.GetConnectionStringSettings(tenantName) ?? OrchardConfiguration.GetConnectionStringSettings(fallbackName);
            if (connectionStringValue != null)
                return connectionStringValue.ConnectionString;

            return null;
        }
    }
}