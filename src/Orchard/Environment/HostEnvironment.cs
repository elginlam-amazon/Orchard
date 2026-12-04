using System;
using System.Linq;
using System.Reflection;

namespace Orchard.Environment
{
    public abstract class HostEnvironment : IHostEnvironment
    {
        public string MapPath(string virtualPath)
        {
            return OrchardHostingEnvironment.MapPath(virtualPath);
        }

        public bool IsAssemblyLoaded(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies().Any(assembly => new AssemblyName(assembly.FullName).Name == name);
        }

        public abstract void RestartAppDomain();
    }
}