using Autofac.Configuration;
using Autofac.Core;
using Microsoft.Extensions.Configuration;

namespace Orchard.Environment.AutofacUtil
{
    /// <summary>
    /// Creates Autofac modules from the optional XML configuration files (~/Config/Host.config, ~/Config/Sites.config...).
    /// The files use the Autofac.Configuration 4 schema, within an optional "autofac" element.
    /// </summary>
    public static class AutofacConfiguration
    {
        public static IModule CreateModule(string path)
        {
            var configuration = new ConfigurationBuilder()
                .AddXmlFile(path, optional: false, reloadOnChange: false)
                .Build();

            var section = configuration.GetSection(ConfigurationSettingsReaderConstants.DefaultSectionName);
            return new ConfigurationModule(section.Exists() ? (IConfiguration)section : configuration);
        }
    }
}
