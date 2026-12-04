using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Orchard.Environment;
using Orchard.Exceptions;
using Orchard.Logging;

namespace Orchard.FileSystems.VirtualPath
{
    public class DefaultVirtualPathProvider : IVirtualPathProvider
    {
        public DefaultVirtualPathProvider()
        {
            Logger = NullLogger.Instance;
        }

        public ILogger Logger { get; set; }

        public virtual string GetDirectoryName(string virtualPath)
        {
            return Path.GetDirectoryName(virtualPath).Replace(Path.DirectorySeparatorChar, '/');
        }

        public virtual IEnumerable<string> ListFiles(string path)
        {
            var basePath = ToAppRelativeDirectory(path);
            return Directory.EnumerateFiles(MapPath(path))
                .Select(f => basePath + Path.GetFileName(f));
        }

        public virtual IEnumerable<string> ListDirectories(string path)
        {
            var basePath = ToAppRelativeDirectory(path);
            return Directory.EnumerateDirectories(MapPath(path))
                .Select(d => basePath + Path.GetFileName(d) + "/");
        }

        public virtual string Combine(params string[] paths)
        {
            return Path.Combine(paths).Replace(Path.DirectorySeparatorChar, '/');
        }

        public virtual string ToAppRelative(string virtualPath)
        {
            if (IsMalformedVirtualPath(virtualPath))
                return null;

            try
            {
                string result = NormalizeAppRelative(virtualPath);

                // In some cases, ToAppRelative doesn't normalize the path. In those cases,
                // the path is invalid.
                // Example:
                //   ApplicationPath: /Foo
                //   VirtualPath    : ~/Bar/../Blah/Blah2
                //   Result         : /Blah/Blah2  <= that is not an app relative path!
                if (!result.StartsWith("~/"))
                {
                    Logger.Information("Path '{0}' cannot be made app relative: Path returned ('{1}') is not app relative.", virtualPath, result);
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                if (ex.IsFatal())
                {
                    throw;
                }
                // The initial path might have been invalid (e.g. path indicates a path outside the application root)
                Logger.Information(ex, "Path '{0}' cannot be made app relative", virtualPath);
                return null;
            }
        }

        /// <summary>
        /// We want to reject path that contains ".." going outside of the application root.
        /// ToAppRelative does that already, but we want to do the same while avoiding exceptions.
        /// 
        /// Note: This method doesn't detect all cases of malformed paths, it merely checks
        ///       for *some* cases of malformed paths, so this is not a replacement for full virtual path
        ///       verification through VirtualPathUtilty methods.
        ///       In other words, !IsMalformed does *not* imply "IsWellformed".
        /// </summary>
        public bool IsMalformedVirtualPath(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath))
                return true;

            if (virtualPath.IndexOf("..") >= 0)
            {
                virtualPath = virtualPath.Replace(Path.DirectorySeparatorChar, '/');
                string rootPrefix = virtualPath.StartsWith("~/") ? "~/" : virtualPath.StartsWith("/") ? "/" : "";
                if (!string.IsNullOrEmpty(rootPrefix))
                {
                    string[] terms = virtualPath.Substring(rootPrefix.Length).Split('/');
                    int depth = 0;
                    foreach (var term in terms)
                    {
                        if (term == "..")
                        {
                            if (depth == 0)
                            {
                                Logger.Information("Path '{0}' cannot be made app relative: Too many '..'", virtualPath);
                                return true;
                            }
                            depth--;
                        }
                        else
                        {
                            depth++;
                        }
                    }
                }
            }

            return false;
        }

        public virtual Stream OpenFile(string virtualPath)
        {
            return File.OpenRead(MapPath(virtualPath));
        }

        private string ToAppRelativeDirectory(string path)
        {
            var appRelative = NormalizeAppRelative(path) ?? path;
            return appRelative.EndsWith("/") ? appRelative : appRelative + "/";
        }

        /// <summary>
        /// Converts a virtual path to an application relative path ("~/..."), resolving "." and ".." segments.
        /// </summary>
        private static string NormalizeAppRelative(string virtualPath)
        {
            var relativePath = OrchardHostingEnvironment.ToRelativePath(virtualPath);
            var segments = new List<string>();
            foreach (var segment in relativePath.Split('/'))
            {
                if (segment == "." || segment.Length == 0)
                    continue;
                if (segment == "..")
                {
                    if (segments.Count == 0)
                        throw new ArgumentException("The virtual path '" + virtualPath + "' goes outside of the application.", nameof(virtualPath));
                    segments.RemoveAt(segments.Count - 1);
                    continue;
                }
                segments.Add(segment);
            }

            var result = "~/" + string.Join("/", segments);
            if (virtualPath.EndsWith("/") && segments.Count > 0)
                result += "/";
            return result;
        }

        public virtual StreamWriter CreateText(string virtualPath)
        {
            return File.CreateText(MapPath(virtualPath));
        }

        public virtual Stream CreateFile(string virtualPath)
        {
            return File.Create(MapPath(virtualPath));
        }

        public virtual DateTime GetFileLastWriteTimeUtc(string virtualPath)
        {
            return File.GetLastWriteTimeUtc(MapPath(virtualPath));
        }

        public string GetFileHash(string virtualPath)
        {
            return GetFileHash(virtualPath, new[] { virtualPath });
        }

        public string GetFileHash(string virtualPath, IEnumerable<string> dependencies)
        {
            // The hash combines the path, last write time and size of each dependency.
            var builder = new StringBuilder();
            foreach (var dependency in dependencies)
            {
                var physicalPath = MapPath(dependency);
                builder.Append(dependency.ToLowerInvariant());
                if (File.Exists(physicalPath))
                {
                    var fileInfo = new FileInfo(physicalPath);
                    builder.Append(';').Append(fileInfo.LastWriteTimeUtc.Ticks).Append(';').Append(fileInfo.Length);
                }
                else if (Directory.Exists(physicalPath))
                {
                    builder.Append(';').Append(Directory.GetLastWriteTimeUtc(physicalPath).Ticks);
                }
                builder.Append('|');
            }

            using (var sha256 = SHA256.Create())
            {
                return Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString())));
            }
        }

        public virtual void DeleteFile(string virtualPath)
        {
            File.Delete(MapPath(virtualPath));
        }

        public virtual string MapPath(string virtualPath)
        {
            return OrchardHostingEnvironment.MapPath(virtualPath);
        }

        public virtual bool FileExists(string virtualPath)
        {
            var physicalPath = MapPath(virtualPath);
            return physicalPath != null && File.Exists(physicalPath);
        }

        public virtual bool TryFileExists(string virtualPath)
        {
            if (IsMalformedVirtualPath(virtualPath))
                return false;

            try
            {
                return FileExists(virtualPath);
            }
            catch (Exception ex)
            {
                if (ex.IsFatal())
                {
                    throw;
                }
                Logger.Information(ex, "File '{0}' can not be checked for existence. Assuming doesn't exist.", virtualPath);
                return false;
            }
        }

        public virtual bool DirectoryExists(string virtualPath)
        {
            var physicalPath = MapPath(virtualPath);
            return physicalPath != null && Directory.Exists(physicalPath);
        }

        public virtual void CreateDirectory(string virtualPath)
        {
            Directory.CreateDirectory(MapPath(virtualPath));
        }

        public virtual void DeleteDirectory(string virtualPath)
        {
            Directory.Delete(MapPath(virtualPath));
        }
    }
}