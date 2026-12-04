using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Orchard.Environment.Extensions.Compilers;
using Orchard.Exceptions;
using Orchard.FileSystems.VirtualPath;
using Orchard.Logging;

namespace Orchard.Environment
{
    public interface IBuildManager : IDependency
    {
        IEnumerable<Assembly> GetReferencedAssemblies();
        bool HasReferencedAssembly(string name);
        Assembly GetReferencedAssembly(string name);
        Assembly GetCompiledAssembly(string virtualPath);
    }

    public class DefaultBuildManager : IBuildManager
    {
        private readonly IVirtualPathProvider _virtualPathProvider;
        private readonly IAssemblyLoader _assemblyLoader;
        private readonly Lazy<IExtensionCompiler> _extensionCompiler;
        private readonly ConcurrentDictionary<string, Tuple<string, Assembly>> _compiledAssemblies = new ConcurrentDictionary<string, Tuple<string, Assembly>>(StringComparer.OrdinalIgnoreCase);

        public ILogger Logger { get; set; }

        public DefaultBuildManager(
            IVirtualPathProvider virtualPathProvider,
            IAssemblyLoader assemblyLoader,
            Lazy<IExtensionCompiler> extensionCompiler)
        {

            _virtualPathProvider = virtualPathProvider;
            _assemblyLoader = assemblyLoader;
            _extensionCompiler = extensionCompiler;

            Logger = NullLogger.Instance;
        }

        public IEnumerable<Assembly> GetReferencedAssemblies()
        {
            // The assemblies deployed with the application.
            var binFolder = AppContext.BaseDirectory;
            foreach (var file in Directory.EnumerateFiles(binFolder, "*.dll"))
            {
                Assembly assembly = null;
                try
                {
                    assembly = _assemblyLoader.Load(AssemblyName.GetAssemblyName(file).FullName);
                }
                catch (BadImageFormatException)
                {
                    // Native libraries are not assemblies.
                }

                if (assembly != null)
                    yield return assembly;
            }
        }

        public bool HasReferencedAssembly(string name)
        {
            var assemblyPath = _virtualPathProvider.Combine("~/bin", name + ".dll");
            return _virtualPathProvider.FileExists(assemblyPath) || File.Exists(Path.Combine(AppContext.BaseDirectory, name + ".dll"));
        }

        public Assembly GetReferencedAssembly(string name)
        {
            if (!HasReferencedAssembly(name))
                return null;

            return _assemblyLoader.Load(name);
        }

        /// <summary>
        /// Compiles a module project file (.csproj) to an assembly.
        /// The assembly is compiled again when the project or its source files change.
        /// </summary>
        public Assembly GetCompiledAssembly(string virtualPath)
        {
            try
            {
                if (!virtualPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    Logger.Warning("Only project files can be compiled ({0}).", virtualPath);
                    return null;
                }

                var context = new CompileExtensionContext
                {
                    VirtualPath = virtualPath,
                    AssemblyBuilder = new RoslynAssemblyBuilder(GetPreprocessorSymbols())
                };

                var hash = _virtualPathProvider.GetFileHash(virtualPath);
                if (_compiledAssemblies.TryGetValue(virtualPath, out var cached) && cached.Item1 == hash)
                {
                    return cached.Item2;
                }

                _extensionCompiler.Value.Compile(context);

                var assembly = ((RoslynAssemblyBuilder)context.AssemblyBuilder).Build(Path.GetFileNameWithoutExtension(virtualPath));
                _compiledAssemblies[virtualPath] = Tuple.Create(hash, assembly);
                return assembly;
            }
            catch (Exception ex)
            {
                if (ex.IsFatal())
                {
                    throw;
                }
                Logger.Warning(ex, "Error when compiling assembly under {0}.", virtualPath);
                return null;
            }
        }

        private static IEnumerable<string> GetPreprocessorSymbols()
        {
            var orchardVersion = new AssemblyName(typeof(IDependency).Assembly.FullName).Version;
            return new[] { "TRACE", $"ORCHARD_{orchardVersion.Major}_{orchardVersion.Minor}" };
        }
    }
}
