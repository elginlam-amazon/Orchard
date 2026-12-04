using System;
using Microsoft.Extensions.Configuration;
using Orchard.Environment.Configuration;

namespace Orchard.Email.Services
{
    /// <summary>
    /// Application level SMTP settings. Replaces the <c>system.net/mailSettings/smtp</c> section of Web.config,
    /// which does not exist on .NET (Core). The values are read from the "Smtp" section of the application
    /// configuration (appsettings.json, environment variables...), e.g.
    /// <code>"Smtp": { "From": "noreply@example.com", "DeliveryMethod": "Network", "Host": "localhost", "Port": 25, "EnableSsl": false, "DefaultCredentials": false, "UserName": "", "Password": "" }</code>
    /// </summary>
    public class SmtpConfiguration
    {
        public const string SectionName = "Smtp";

        public string From { get; set; }
        public string DeliveryMethod { get; set; } = "Network";
        public string Host { get; set; }
        public int Port { get; set; } = 25;
        public bool EnableSsl { get; set; }
        public bool DefaultCredentials { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }

        public bool IsNetworkDelivery => string.Equals(DeliveryMethod, "Network", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Returns the configured SMTP settings, or <c>null</c> when no "Smtp" section is configured.
        /// </summary>
        public static SmtpConfiguration Get()
        {
            var section = OrchardConfiguration.GetSection(SectionName);
            if (section == null || !section.Exists())
            {
                return null;
            }

            var configuration = new SmtpConfiguration();
            section.Bind(configuration);
            return configuration;
        }
    }
}
