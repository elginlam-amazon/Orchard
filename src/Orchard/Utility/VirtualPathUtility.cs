using System;
using System.Collections.Generic;
using System.IO;
using Orchard.Environment;

namespace Orchard
{
    /// <summary>
    /// Virtual path manipulation ("~/..." application relative paths and "/..." absolute paths),
    /// with the same behavior as System.Web.VirtualPathUtility.
    /// </summary>
    public static class VirtualPathUtility
    {
        private static readonly Microsoft.AspNetCore.Http.HttpContextAccessor _httpContextAccessor = new Microsoft.AspNetCore.Http.HttpContextAccessor();

        /// <summary>
        /// The virtual path of the application: the path base of the current request, or the configured application path.
        /// </summary>
        private static string ApplicationPath
        {
            get
            {
                var pathBase = _httpContextAccessor.HttpContext?.Request.PathBase;
                if (pathBase.HasValue && pathBase.Value.HasValue)
                    return pathBase.Value.Value;

                return OrchardHostingEnvironment.ApplicationVirtualPath;
            }
        }

        public static bool IsAppRelative(string virtualPath)
        {
            if (virtualPath == null)
                throw new ArgumentNullException(nameof(virtualPath));

            return virtualPath.StartsWith("~") && (virtualPath.Length == 1 || virtualPath[1] == '/' || virtualPath[1] == '\\');
        }

        public static bool IsAbsolute(string virtualPath)
        {
            if (virtualPath == null)
                throw new ArgumentNullException(nameof(virtualPath));

            return virtualPath.StartsWith("/") || virtualPath.StartsWith("\\");
        }

        public static string ToAbsolute(string virtualPath)
        {
            return ToAbsolute(virtualPath, ApplicationPath);
        }

        public static string ToAbsolute(string virtualPath, string applicationPath)
        {
            if (virtualPath == null)
                throw new ArgumentNullException(nameof(virtualPath));

            if (IsAbsolute(virtualPath))
                return Normalize(virtualPath);

            if (!IsAppRelative(virtualPath))
                throw new ArgumentException("The relative virtual path '" + virtualPath + "' is not allowed here.", nameof(virtualPath));

            var appPath = string.IsNullOrEmpty(applicationPath) ? "/" : applicationPath;
            return Normalize(AppendTrailingSlash(appPath) + virtualPath.Substring(1).TrimStart('/', '\\'));
        }

        public static string ToAppRelative(string virtualPath)
        {
            return ToAppRelative(virtualPath, ApplicationPath);
        }

        public static string ToAppRelative(string virtualPath, string applicationPath)
        {
            if (virtualPath == null)
                throw new ArgumentNullException(nameof(virtualPath));

            if (IsAppRelative(virtualPath))
                return "~" + Normalize(virtualPath.Substring(1).Length == 0 ? "/" : virtualPath.Substring(1));

            if (!IsAbsolute(virtualPath))
                throw new ArgumentException("The relative virtual path '" + virtualPath + "' is not allowed here.", nameof(virtualPath));

            var normalized = Normalize(virtualPath);
            var appPath = RemoveTrailingSlash(string.IsNullOrEmpty(applicationPath) ? "/" : applicationPath) ?? "";
            if (appPath.Length == 0 || appPath == "/")
                return "~" + normalized;

            if (normalized.Equals(appPath, StringComparison.OrdinalIgnoreCase))
                return "~/";

            if (normalized.StartsWith(appPath + "/", StringComparison.OrdinalIgnoreCase))
                return "~" + normalized.Substring(appPath.Length);

            return normalized;
        }

        public static string Combine(string basePath, string relativePath)
        {
            if (basePath == null)
                throw new ArgumentNullException(nameof(basePath));
            if (relativePath == null)
                throw new ArgumentNullException(nameof(relativePath));

            if (IsAbsolute(relativePath) || IsAppRelative(relativePath))
                return relativePath;

            var baseDirectory = basePath.EndsWith("/") ? basePath : basePath.Substring(0, basePath.LastIndexOf('/') + 1);
            var combined = baseDirectory + relativePath;

            if (IsAppRelative(combined))
                return "~" + Normalize(combined.Substring(1));

            return Normalize(combined);
        }

        public static string AppendTrailingSlash(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath))
                return virtualPath;

            return virtualPath.EndsWith("/") ? virtualPath : virtualPath + "/";
        }

        public static string RemoveTrailingSlash(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath))
                return null;

            return virtualPath.Length > 1 && virtualPath.EndsWith("/") ? virtualPath.Substring(0, virtualPath.Length - 1) : virtualPath;
        }

        public static string GetExtension(string virtualPath)
        {
            return Path.GetExtension(virtualPath);
        }

        public static string GetFileName(string virtualPath)
        {
            return Path.GetFileName(virtualPath);
        }

        public static string GetDirectory(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath))
                throw new ArgumentNullException(nameof(virtualPath));

            var path = RemoveTrailingSlash(virtualPath);
            var index = path.LastIndexOf('/');
            return index < 0 ? null : path.Substring(0, index + 1);
        }

        /// <summary>
        /// Resolves the "." and ".." segments of an absolute virtual path.
        /// </summary>
        private static string Normalize(string path)
        {
            path = path.Replace('\\', '/');
            if (path.IndexOf("./", StringComparison.Ordinal) < 0 && !path.EndsWith("/.") && !path.EndsWith("/.."))
                return path;

            var segments = new List<string>();
            foreach (var segment in path.Split('/'))
            {
                if (segment == ".")
                    continue;
                if (segment == "..")
                {
                    if (segments.Count <= 1)
                        throw new ArgumentException("The virtual path '" + path + "' goes outside of the application.", nameof(path));
                    segments.RemoveAt(segments.Count - 1);
                    continue;
                }
                segments.Add(segment);
            }

            return string.Join("/", segments);
        }
    }
}
