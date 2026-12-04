
namespace Orchard.Environment.Extensions.Helpers
{
    public static class PathHelpers
    {
        public static string GetPhysicalPath(string path)
        {
            if (path.StartsWith("~") && OrchardHostingEnvironment.IsHosted)
            {
                return OrchardHostingEnvironment.MapPath(path);
            }
            return path;
        }
    }
}