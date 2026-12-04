namespace Orchard.Security.Providers
{
    public class DefaultSslSettingsProvider : ISslSettingsProvider
    {
        /// <summary>
        /// Whether the authentication cookie requires SSL. Defaults to false (the default of the forms authentication
        /// "requireSSL" setting) and can be changed with the HostComponents.config file.
        /// </summary>
        public bool RequireSSL { get; set; }

        public DefaultSslSettingsProvider()
        {
            RequireSSL = false;
        }

        public bool GetRequiresSSL()
        {
            return RequireSSL;
        }
    }
}
