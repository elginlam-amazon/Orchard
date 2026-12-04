using System;
using System.IO;
using Microsoft.Extensions.FileProviders;

namespace Orchard.Environment
{
    /// <summary>
    /// Physical location of the web application, set when the host starts.
    /// Application relative ("~/") virtual paths are resolved against the content root of the web application.
    /// </summary>
    public static class OrchardHostingEnvironment
    {
        private static Action _shutdown;
        private static PhysicalFileProvider _fileProvider;

        /// <summary>
        /// The physical path of the web application (the content root), or null when not hosted.
        /// </summary>
        public static string ApplicationPhysicalPath { get; private set; }

        /// <summary>
        /// The virtual path of the application root.
        /// </summary>
        public static string ApplicationVirtualPath { get; private set; } = "/";

        public static bool IsHosted => ApplicationPhysicalPath != null;

        /// <summary>
        /// File provider over the content root of the web application.
        /// </summary>
        public static IFileProvider FileProvider => _fileProvider;

        /// <summary>
        /// Initializes the hosting environment.
        /// </summary>
        /// <param name="applicationPhysicalPath">The content root of the web application.</param>
        /// <param name="shutdown">The action stopping the application, used to restart it.</param>
        public static void Initialize(string applicationPhysicalPath, Action shutdown = null)
        {
            if (string.IsNullOrEmpty(applicationPhysicalPath))
                throw new ArgumentNullException(nameof(applicationPhysicalPath));

            ApplicationPhysicalPath = Path.GetFullPath(applicationPhysicalPath);
            _fileProvider?.Dispose();
            _fileProvider = new PhysicalFileProvider(ApplicationPhysicalPath);
            _shutdown = shutdown;
        }

        /// <summary>
        /// Maps an application relative ("~/..."), root relative ("/...") or relative virtual path to a physical path.
        /// Returns null when the application is not hosted.
        /// </summary>
        public static string MapPath(string virtualPath)
        {
            if (!IsHosted || virtualPath == null)
                return null;

            var relativePath = ToRelativePath(virtualPath);
            var physicalPath = Path.GetFullPath(Path.Combine(ApplicationPhysicalPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));

            if (!physicalPath.StartsWith(ApplicationPhysicalPath, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The virtual path '" + virtualPath + "' maps outside of the application.", nameof(virtualPath));

            return physicalPath;
        }

        /// <summary>
        /// Converts a virtual path to a path relative to the application root, without leading slash.
        /// </summary>
        public static string ToRelativePath(string virtualPath)
        {
            var path = virtualPath.Replace('\\', '/');
            if (path.StartsWith("~"))
                path = path.Substring(1);

            var applicationVirtualPath = ApplicationVirtualPath.TrimEnd('/');
            if (applicationVirtualPath.Length > 0 && path.StartsWith(applicationVirtualPath + "/", StringComparison.OrdinalIgnoreCase))
                path = path.Substring(applicationVirtualPath.Length);

            return path.TrimStart('/');
        }

        /// <summary>
        /// Converts a physical path inside the application to an application relative virtual path ("~/...").
        /// </summary>
        public static string ToAppRelative(string physicalPath)
        {
            if (!IsHosted)
                return physicalPath;

            var fullPath = Path.GetFullPath(physicalPath);
            if (!fullPath.StartsWith(ApplicationPhysicalPath, StringComparison.OrdinalIgnoreCase))
                return null;

            return "~/" + fullPath.Substring(ApplicationPhysicalPath.Length).TrimStart(Path.DirectorySeparatorChar, '/').Replace(Path.DirectorySeparatorChar, '/');
        }

        /// <summary>
        /// Stops the application so that the process manager (IIS, a service manager, a container orchestrator) restarts it.
        /// </summary>
        public static void InitiateShutdown()
        {
            _shutdown?.Invoke();
        }
    }
}
