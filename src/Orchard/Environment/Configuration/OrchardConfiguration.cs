using System.Configuration;
using Microsoft.Extensions.Configuration;

namespace Orchard.Environment.Configuration
{
    /// <summary>
    /// Application settings and connection strings of the web application.
    /// The values come from the ASP.NET Core configuration (the "AppSettings" and "ConnectionStrings" sections of appsettings.json,
    /// environment variables...) and, when missing, from the application configuration file read by <see cref="ConfigurationManager"/>.
    /// </summary>
    public static class OrchardConfiguration
    {
        private const string AppSettingsSection = "AppSettings";

        private static IConfiguration _configuration;

        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public static string GetAppSetting(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            return _configuration?[AppSettingsSection + ConfigurationPath.KeyDelimiter + name] ?? System.Configuration.ConfigurationManager.AppSettings[name];
        }

        /// <summary>
        /// Returns a section of the ASP.NET Core configuration, or <c>null</c> when the configuration was not initialized.
        /// </summary>
        public static IConfigurationSection GetSection(string key)
        {
            return _configuration?.GetSection(key);
        }

        public static string GetConnectionString(string name)
        {
            return GetConnectionStringSettings(name)?.ConnectionString;
        }

        public static ConnectionStringSettings GetConnectionStringSettings(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            var connectionString = _configuration?.GetConnectionString(name);
            if (connectionString != null)
                return new ConnectionStringSettings(name, connectionString);

            return System.Configuration.ConfigurationManager.ConnectionStrings[name];
        }
    }
}
