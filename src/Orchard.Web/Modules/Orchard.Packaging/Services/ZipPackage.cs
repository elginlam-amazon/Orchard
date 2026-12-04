using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NuGet.Packaging;
using NuGet.Versioning;

namespace Orchard.Packaging.Services
{
    /// <summary>
    /// An Orchard extension package (a NuGet package containing the files of a module or a theme in its "Content" folder).
    /// </summary>
    public interface IPackage
    {
        string Id { get; }
        NuGetVersion Version { get; }
        string Title { get; }
        string Description { get; }
        IEnumerable<PackageDependencyGroup> DependencyGroups { get; }
        IEnumerable<IPackageFile> GetFiles();
    }

    /// <summary>
    /// A file of a package. The path uses '/' separators and is relative to the root of the package.
    /// </summary>
    public interface IPackageFile
    {
        string Path { get; }
        Stream GetStream();
    }

    /// <summary>
    /// A package read from a .nupkg file or stream.
    /// </summary>
    public class ZipPackage : IPackage
    {
        private readonly byte[] _content;

        public ZipPackage(string fileName)
            : this(File.ReadAllBytes(fileName))
        {
        }

        public ZipPackage(Stream stream)
            : this(ReadAllBytes(stream))
        {
        }

        private ZipPackage(byte[] content)
        {
            _content = content;

            using (var reader = OpenReader())
            {
                var nuspec = reader.NuspecReader;
                Id = nuspec.GetId();
                Version = nuspec.GetVersion();
                Title = nuspec.GetTitle();
                Description = nuspec.GetDescription();
                DependencyGroups = nuspec.GetDependencyGroups().ToList();
            }
        }

        public string Id { get; private set; }
        public NuGetVersion Version { get; private set; }
        public string Title { get; private set; }
        public string Description { get; private set; }
        public IEnumerable<PackageDependencyGroup> DependencyGroups { get; private set; }

        public IEnumerable<IPackageFile> GetFiles()
        {
            using (var reader = OpenReader())
            {
                return reader.GetFiles()
                    .Where(path => !IsPackageMetadataFile(path))
                    .Select(path => (IPackageFile)new ZipPackageFile(this, path))
                    .ToList();
            }
        }

        private PackageArchiveReader OpenReader()
        {
            return new PackageArchiveReader(new MemoryStream(_content, false));
        }

        private Stream OpenFile(string path)
        {
            using (var reader = OpenReader())
            using (var stream = reader.GetStream(path))
            {
                var result = new MemoryStream();
                stream.CopyTo(result);
                result.Seek(0, SeekOrigin.Begin);
                return result;
            }
        }

        /// <summary>
        /// The manifest and the packaging files of the archive are not files of the package.
        /// </summary>
        private static bool IsPackageMetadataFile(string path)
        {
            return path.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase) && !path.Contains("/")
                || path.EndsWith(".psmdcp", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("_rels/", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("package/", StringComparison.OrdinalIgnoreCase)
                || path.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase)
                || path.Equals(".signature.p7s", StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] ReadAllBytes(Stream stream)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            using (var memoryStream = new MemoryStream())
            {
                stream.CopyTo(memoryStream);
                return memoryStream.ToArray();
            }
        }

        private class ZipPackageFile : IPackageFile
        {
            private readonly ZipPackage _package;

            public ZipPackageFile(ZipPackage package, string path)
            {
                _package = package;
                Path = path;
            }

            public string Path { get; private set; }

            public Stream GetStream()
            {
                return _package.OpenFile(Path);
            }
        }
    }
}
