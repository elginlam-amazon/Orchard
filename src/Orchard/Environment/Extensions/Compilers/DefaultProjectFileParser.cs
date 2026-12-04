using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Orchard.Caching;
using Orchard.FileSystems.WebSite;
using Orchard.Logging;

namespace Orchard.Environment.Extensions.Compilers
{
    public class DefaultProjectFileParser : IProjectFileParser
    {
        private readonly IWebSiteFolder _webSiteFolder;

        private readonly ICacheManager _cacheManager;

        public DefaultProjectFileParser(IWebSiteFolder webSiteFolder, ICacheManager cacheManager)
        {
            _webSiteFolder = webSiteFolder;
            _cacheManager = cacheManager;

            Logger = NullLogger.Instance;
        }

        ILogger Logger { get; set; }
        public bool DisableMonitoring { get; set; }

        public ProjectFileDescriptor Parse(string virtualPath)
        {
            return _cacheManager.Get(virtualPath, true,
                ctx =>
                {
                    if (!DisableMonitoring)
                    {
                        Logger.Debug("Monitoring virtual path \"{0}\"", virtualPath);
                        ctx.Monitor(_webSiteFolder.WhenPathChanges(virtualPath));
                    }

                    string content = _webSiteFolder.ReadFile(virtualPath);
                    ProjectFileDescriptor descriptor;
                    XDocument document;
                    using (var reader = new StringReader(content))
                    {
                        document = XDocument.Load(XmlReader.Create(reader));
                        descriptor = Parse(document);
                    }

                    if (string.IsNullOrEmpty(descriptor.AssemblyName))
                    {
                        descriptor.AssemblyName = Path.GetFileNameWithoutExtension(virtualPath);
                    }

                    // SDK-style projects include the source files of the project folder by default.
                    if (IsSdkProject(document) && !descriptor.SourceFilenames.Any())
                    {
                        descriptor.SourceFilenames = GetDefaultSourceFilenames(document, virtualPath).ToArray();
                    }

                    return descriptor;
                });
        }

        public ProjectFileDescriptor Parse(Stream stream)
        {
            using (var reader = new StreamReader(stream))
            {
                return Parse(reader);
            }
        }

        public ProjectFileDescriptor Parse(TextReader reader)
        {
            var document = XDocument.Load(XmlReader.Create(reader));
            return Parse(document);
        }

        private static ProjectFileDescriptor Parse(XDocument document)
        {
            RemoveNamespaces(document);
            return new ProjectFileDescriptor
            {
                AssemblyName = GetAssemblyName(document),
                SourceFilenames = GetSourceFilenames(document).ToArray(),
                References = GetReferences(document).ToArray()
            };
        }

        private static string GetAssemblyName(XDocument document)
        {
            return document
                .Elements(ns("Project"))
                .Elements(ns("PropertyGroup"))
                .Elements(ns("AssemblyName"))
                .Select(e => e.Value)
                .SingleOrDefault();
        }

        private static IEnumerable<string> GetSourceFilenames(XDocument document)
        {
            return document
                .Elements(ns("Project"))
                .Elements(ns("ItemGroup"))
                .Elements(ns("Compile"))
                .Attributes("Include")
                .Select(c => c.Value);
        }

        private static IEnumerable<ReferenceDescriptor> GetReferences(XDocument document)
        {
            var assemblyReferences = document
                .Elements(ns("Project"))
                .Elements(ns("ItemGroup"))
                .Elements(ns("Reference"))
                .Where(c => c.Attribute("Include") != null)
                .Select(c =>
                {
                    string path = null;
                    XElement attribute = c.Elements(ns("HintPath")).FirstOrDefault();
                    if (attribute != null)
                    {
                        path = attribute.Value;
                    }

                    return new ReferenceDescriptor
                    {
                        SimpleName = ExtractAssemblyName(c.Attribute("Include").Value),
                        FullName = c.Attribute("Include").Value,
                        Path = path,
                        ReferenceType = ReferenceType.Library
                    };
                });

            var projectReferences = document
                .Elements(ns("Project"))
                .Elements(ns("ItemGroup"))
                .Elements(ns("ProjectReference"))
                .Attributes("Include")
                .Select(c => new ReferenceDescriptor
                {
                    SimpleName = Path.GetFileNameWithoutExtension(c.Value),
                    FullName = Path.GetFileNameWithoutExtension(c.Value),
                    Path = c.Value,
                    ReferenceType = ReferenceType.Project
                });

            return assemblyReferences.Union(projectReferences);
        }

        private static bool IsSdkProject(XDocument document)
        {
            return document.Root != null && document.Root.Attribute("Sdk") != null;
        }

        private IEnumerable<string> GetDefaultSourceFilenames(XDocument document, string virtualPath)
        {
            var projectFolder = Path.GetDirectoryName(OrchardHostingEnvironment.MapPath(virtualPath) ?? "");
            if (string.IsNullOrEmpty(projectFolder) || !Directory.Exists(projectFolder))
                return Enumerable.Empty<string>();

            // Folders excluded with Compile Remove="Folder/**" (e.g. nested test projects).
            var removedFolders = document
                .Elements(ns("Project"))
                .Elements(ns("ItemGroup"))
                .Elements(ns("Compile"))
                .Attributes("Remove")
                .Select(a => a.Value.Replace('\\', '/').TrimEnd('*', '/'))
                .Where(v => v.Length > 0)
                .ToList();
            removedFolders.Add("bin");
            removedFolders.Add("obj");

            return Directory.EnumerateFiles(projectFolder, "*.cs", SearchOption.AllDirectories)
                .Select(f => f.Substring(projectFolder.Length + 1).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(f => !removedFolders.Any(r => f.Equals(r, System.StringComparison.OrdinalIgnoreCase) || f.StartsWith(r + "/", System.StringComparison.OrdinalIgnoreCase)));
        }

        private static string ExtractAssemblyName(string value)
        {
            int index = value.IndexOf(',');
            return index < 0 ? value : value.Substring(0, index);
        }

        private static XName ns(string name)
        {
            return XName.Get(name);
        }

        /// <summary>
        /// Removes the MSBuild 2003 namespace of legacy project files, so that legacy and SDK-style projects are read the same way.
        /// </summary>
        private static XDocument RemoveNamespaces(XDocument document)
        {
            foreach (var element in document.Descendants())
            {
                element.Name = element.Name.LocalName;
                element.Attributes().Where(a => a.IsNamespaceDeclaration).Remove();
            }
            return document;
        }
    }
}