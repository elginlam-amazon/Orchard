using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Xml.Linq;

namespace Orchard.Packaging.GalleryServer
{
    /// <summary>
    /// Reads the packages of an Orchard gallery feed (an OData Atom feed exposing PublishedPackage entities).
    /// The packages are downloaded once, then the queries are executed in memory.
    /// </summary>
    public class GalleryFeedContext
    {
        private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
        private static readonly XNamespace DataServices = "http://schemas.microsoft.com/ado/2007/08/dataservices";
        private static readonly XNamespace Metadata = "http://schemas.microsoft.com/ado/2007/08/dataservices/metadata";

        private static readonly HttpClient _httpClient = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        });

        private readonly Uri _serviceRoot;
        private readonly Dictionary<PublishedPackage, Uri> _readStreamUris = new Dictionary<PublishedPackage, Uri>();

        public GalleryFeedContext(Uri serviceRoot)
        {
            _serviceRoot = serviceRoot ?? throw new ArgumentNullException(nameof(serviceRoot));
        }

        /// <summary>
        /// Properties of the feed entries that are not known by the model are ignored (they always are).
        /// </summary>
        public bool IgnoreMissingProperties { get; set; }

        public IQueryable<PublishedPackage> Packages => LoadPackages(false).AsQueryable();

        public IQueryable<PublishedPackage> PackagesWithScreenshots => LoadPackages(true).AsQueryable();

        /// <summary>
        /// Returns the URI of the package file (the media resource of the feed entry).
        /// </summary>
        public Uri GetReadStreamUri(PublishedPackage package)
        {
            Uri uri;
            return _readStreamUris.TryGetValue(package, out uri) ? uri : null;
        }

        private IList<PublishedPackage> LoadPackages(bool includeScreenshots)
        {
            var packages = new List<PublishedPackage>();
            var url = new Uri(_serviceRoot.ToString().TrimEnd('/') + "/Packages" + (includeScreenshots ? "?$expand=Screenshots" : ""));

            // follow the "next" links of the paged feed
            while (url != null)
            {
                var feed = XDocument.Parse(_httpClient.GetStringAsync(url).GetAwaiter().GetResult());
                foreach (var entry in feed.Root.Elements(Atom + "entry"))
                {
                    var package = ReadPackage(entry);
                    packages.Add(package);

                    var content = entry.Element(Atom + "content");
                    var source = content?.Attribute("src")?.Value;
                    if (!string.IsNullOrEmpty(source))
                    {
                        _readStreamUris[package] = new Uri(url, source);
                    }
                }

                var next = feed.Root.Elements(Atom + "link").FirstOrDefault(link => (string)link.Attribute("rel") == "next");
                url = next != null ? new Uri(url, (string)next.Attribute("href")) : null;
            }

            return packages;
        }

        private static PublishedPackage ReadPackage(XElement entry)
        {
            var properties = GetProperties(entry);

            var package = new PublishedPackage
            {
                Id = GetString(properties, "Id"),
                Version = GetString(properties, "Version"),
                Title = GetString(properties, "Title"),
                Authors = GetString(properties, "Authors"),
                PackageType = GetString(properties, "PackageType"),
                Summary = GetString(properties, "Summary"),
                Description = GetString(properties, "Description"),
                Copyright = GetString(properties, "Copyright"),
                PackageHashAlgorithm = GetString(properties, "PackageHashAlgorithm"),
                PackageHash = GetString(properties, "PackageHash"),
                PackageSize = GetValue(properties, "PackageSize", long.Parse),
                Price = GetValue(properties, "Price", s => decimal.Parse(s, CultureInfo.InvariantCulture)),
                RequireLicenseAcceptance = GetValue(properties, "RequireLicenseAcceptance", bool.Parse),
                IsLatestVersion = GetValue(properties, "IsLatestVersion", bool.Parse),
                VersionRating = GetValue(properties, "VersionRating", s => double.Parse(s, CultureInfo.InvariantCulture)),
                VersionRatingsCount = GetValue(properties, "VersionRatingsCount", int.Parse),
                VersionDownloadCount = GetValue(properties, "VersionDownloadCount", int.Parse),
                Created = GetValue(properties, "Created", ParseDate),
                LastUpdated = GetValue(properties, "LastUpdated", ParseDate),
                Published = GetValue(properties, "Published", ParseDate),
                ExternalPackageUrl = GetString(properties, "ExternalPackageUrl"),
                ProjectUrl = GetString(properties, "ProjectUrl"),
                LicenseUrl = GetString(properties, "LicenseUrl"),
                IconUrl = GetString(properties, "IconUrl"),
                Rating = GetValue(properties, "Rating", s => double.Parse(s, CultureInfo.InvariantCulture)),
                RatingsCount = GetValue(properties, "RatingsCount", int.Parse),
                DownloadCount = GetValue(properties, "DownloadCount", int.Parse),
                Categories = GetString(properties, "Categories"),
                Tags = GetString(properties, "Tags"),
                Dependencies = GetString(properties, "Dependencies"),
                ReportAbuseUrl = GetString(properties, "ReportAbuseUrl"),
                GalleryDetailsUrl = GetString(properties, "GalleryDetailsUrl"),
            };

            // expanded screenshots
            var screenshotsLink = entry.Elements(Atom + "link").FirstOrDefault(link => ((string)link.Attribute("rel") ?? "").EndsWith("/Screenshots"));
            var screenshotEntries = screenshotsLink?.Element(Metadata + "inline")?.Element(Atom + "feed")?.Elements(Atom + "entry");
            if (screenshotEntries != null)
            {
                foreach (var screenshotEntry in screenshotEntries)
                {
                    var screenshotProperties = GetProperties(screenshotEntry);
                    package.Screenshots.Add(new PublishedScreenshot
                    {
                        Id = GetValue(screenshotProperties, "Id", int.Parse),
                        PublishedPackageId = GetString(screenshotProperties, "PublishedPackageId"),
                        PublishedPackageVersion = GetString(screenshotProperties, "PublishedPackageVersion"),
                        ScreenshotUri = GetString(screenshotProperties, "ScreenshotUri"),
                        Caption = GetString(screenshotProperties, "Caption"),
                    });
                }
            }

            return package;
        }

        private static XElement GetProperties(XElement entry)
        {
            // the properties are in the content, or next to it for media link entries
            return entry.Element(Atom + "content")?.Element(Metadata + "properties") ?? entry.Element(Metadata + "properties") ?? new XElement("properties");
        }

        private static string GetString(XElement properties, string name)
        {
            var element = properties.Element(DataServices + name);
            if (element == null || (string)element.Attribute(Metadata + "null") == "true")
                return null;

            return element.Value;
        }

        private static T GetValue<T>(XElement properties, string name, Func<string, T> parse)
        {
            var value = GetString(properties, name);
            if (string.IsNullOrEmpty(value))
                return default(T);

            try
            {
                return parse(value);
            }
            catch (FormatException)
            {
                return default(T);
            }
        }

        private static DateTime ParseDate(string value)
        {
            return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        }
    }

    public class PublishedPackage
    {
        public string Id { get; set; }
        public string Version { get; set; }
        public string Title { get; set; }
        public string Authors { get; set; }
        public string PackageType { get; set; }
        public string Summary { get; set; }
        public string Description { get; set; }
        public string Copyright { get; set; }
        public string PackageHashAlgorithm { get; set; }
        public string PackageHash { get; set; }
        public long PackageSize { get; set; }
        public decimal Price { get; set; }
        public bool RequireLicenseAcceptance { get; set; }
        public bool IsLatestVersion { get; set; }
        public double VersionRating { get; set; }
        public int VersionRatingsCount { get; set; }
        public int VersionDownloadCount { get; set; }
        public DateTime Created { get; set; }
        public DateTime LastUpdated { get; set; }
        public DateTime Published { get; set; }
        public string ExternalPackageUrl { get; set; }
        public string ProjectUrl { get; set; }
        public string LicenseUrl { get; set; }
        public string IconUrl { get; set; }
        public double Rating { get; set; }
        public int RatingsCount { get; set; }
        public int DownloadCount { get; set; }
        public string Categories { get; set; }
        public string Tags { get; set; }
        public string Dependencies { get; set; }
        public string ReportAbuseUrl { get; set; }
        public string GalleryDetailsUrl { get; set; }
        public Collection<PublishedScreenshot> Screenshots { get; set; } = new Collection<PublishedScreenshot>();
    }

    public class PublishedScreenshot
    {
        public int Id { get; set; }
        public string PublishedPackageId { get; set; }
        public string PublishedPackageVersion { get; set; }
        public string ScreenshotUri { get; set; }
        public string Caption { get; set; }
    }
}
