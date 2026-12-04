using System;
using System.IO;
using System.Linq;
using System.Threading;
using NuGet.Common;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

namespace Orchard.Packaging.Services
{
    /// <summary>
    /// Finds packages in a package source: a local folder containing .nupkg files, or a NuGet feed.
    /// </summary>
    public static class PackageLocator
    {
        /// <summary>
        /// Returns the package with the specified version, or the latest version when no version is specified.
        /// Returns null when the package cannot be found.
        /// </summary>
        public static IPackage FindPackage(string location, string packageId, string version)
        {
            if (string.IsNullOrEmpty(location))
                throw new ArgumentNullException(nameof(location));

            var requestedVersion = string.IsNullOrEmpty(version) ? null : NuGetVersion.Parse(version);

            if (Directory.Exists(location))
            {
                return FindLocalPackage(location, packageId, requestedVersion);
            }

            return FindRemotePackage(location, packageId, requestedVersion);
        }

        private static IPackage FindLocalPackage(string folder, string packageId, NuGetVersion version)
        {
            return Directory.EnumerateFiles(folder, "*.nupkg", SearchOption.AllDirectories)
                .Select(file => new ZipPackage(file))
                .Where(package => package.Id.Equals(packageId, StringComparison.OrdinalIgnoreCase)
                    && (version == null || package.Version == version))
                .OrderByDescending(package => package.Version)
                .FirstOrDefault();
        }

        private static IPackage FindRemotePackage(string feedUrl, string packageId, NuGetVersion version)
        {
            var repository = Repository.Factory.GetCoreV3(feedUrl);
            var resource = repository.GetResourceAsync<FindPackageByIdResource>().GetAwaiter().GetResult();

            using (var cache = new SourceCacheContext { NoCache = true })
            {
                if (version == null)
                {
                    version = resource.GetAllVersionsAsync(packageId, cache, NullLogger.Instance, CancellationToken.None)
                        .GetAwaiter().GetResult()
                        .OrderByDescending(v => v)
                        .FirstOrDefault();

                    if (version == null)
                        return null;
                }

                using (var stream = new MemoryStream())
                {
                    var found = resource.CopyNupkgToStreamAsync(packageId, version, stream, cache, NullLogger.Instance, CancellationToken.None)
                        .GetAwaiter().GetResult();

                    if (!found)
                        return null;

                    stream.Seek(0, SeekOrigin.Begin);
                    return new ZipPackage(stream);
                }
            }
        }
    }
}
