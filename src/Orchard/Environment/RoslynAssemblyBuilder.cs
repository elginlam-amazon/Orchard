using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Orchard.Environment
{
    /// <summary>
    /// Compiles C# source files to an assembly with Roslyn (replaces the ASP.NET build manager compilation of module projects).
    /// </summary>
    public class RoslynAssemblyBuilder : IAssemblyBuilder
    {
        private readonly List<SyntaxTree> _syntaxTrees = new List<SyntaxTree>();
        private readonly Dictionary<string, MetadataReference> _references = new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);
        private readonly CSharpParseOptions _parseOptions;

        public RoslynAssemblyBuilder(IEnumerable<string> preprocessorSymbols = null)
        {
            _parseOptions = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: preprocessorSymbols ?? Enumerable.Empty<string>());

            // The assemblies of the running platform are always referenced.
            var trustedAssemblies = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? "")
                .Split(new[] { Path.PathSeparator }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var trustedAssembly in trustedAssemblies)
            {
                AddReference(trustedAssembly);
            }
        }

        public void AddSourceFile(string path, string contents)
        {
            _syntaxTrees.Add(CSharpSyntaxTree.ParseText(SourceText.From(contents, Encoding.UTF8), _parseOptions, path ?? ""));
        }

        public void AddAssemblyReference(Assembly assembly)
        {
            if (assembly != null && !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                AddReference(assembly.Location);
        }

        private void AddReference(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!_references.ContainsKey(name) && File.Exists(path))
                _references[name] = MetadataReference.CreateFromFile(path);
        }

        /// <summary>
        /// Compiles the collected sources and loads the resulting assembly.
        /// </summary>
        public Assembly Build(string assemblyName)
        {
            // Every loaded assembly is available to the compiled code, like with the ASP.NET build manager.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                AddAssemblyReference(assembly);

            var compilation = CSharpCompilation.Create(
                assemblyName,
                _syntaxTrees,
                _references.Values,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release));

            using (var assemblyStream = new MemoryStream())
            using (var symbolsStream = new MemoryStream())
            {
                var result = compilation.Emit(assemblyStream, symbolsStream);
                if (!result.Success)
                {
                    var errors = result.Diagnostics
                        .Where(d => d.Severity == DiagnosticSeverity.Error)
                        .Select(d => d.ToString());
                    throw new InvalidOperationException("Compilation of '" + assemblyName + "' failed:\r\n" + string.Join("\r\n", errors));
                }

                return Assembly.Load(assemblyStream.ToArray(), symbolsStream.ToArray());
            }
        }
    }
}
