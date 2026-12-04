using System.Configuration;

namespace Orchard.Environment.Configuration
{
    public class AppConfigurationAccessor : IAppConfigurationAccessor
    {
        private readonly ShellSettings _shellSettings;
        public AppConfigurationAccessor(ShellSettings shellSettings)
        {
            _shellSettings = shellSettings;
        }

        public string GetConfiguration(string name)
        {
            var tenantName = string.Format("{0}:{1}", _shellSettings.Name, name);

            var appSettingsValue = OrchardConfiguration.GetAppSetting(tenantName) ?? OrchardConfiguration.GetAppSetting(name);
            if (appSettingsValue != null)
            {
                return appSettingsValue;
            }

            var connectionStringSettings = OrchardConfiguration.GetConnectionStringSettings(tenantName) ?? OrchardConfiguration.GetConnectionStringSettings(name);
            if (connectionStringSettings != null)
            {
                return connectionStringSettings.ConnectionString;
            }

            return string.Empty;
        }
    }
}
