using System.Reflection;

namespace Orchard.Environment
{
    /// <summary>
    /// Collects the source files and the references of an assembly being compiled.
    /// </summary>
    public interface IAssemblyBuilder
    {
        void AddSourceFile(string path, string contents);
        void AddAssemblyReference(Assembly assembly);
    }
}
