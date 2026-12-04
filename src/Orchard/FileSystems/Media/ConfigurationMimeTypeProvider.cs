using Microsoft.AspNetCore.StaticFiles;

namespace Orchard.FileSystems.Media
{
    /// <summary>
    /// Returns the mime-type of the specified file path.
    /// </summary>
    public class ConfigurationMimeTypeProvider : IMimeTypeProvider
    {
        private static readonly FileExtensionContentTypeProvider _contentTypeProvider = new FileExtensionContentTypeProvider();

        /// <summary>
        /// Returns the mime-type of the specified file path.
        /// </summary>
        public string GetMimeType(string path)
        {
            // Returns "application/octet-stream" for unmapped / unkown file types.
            string contentType;
            return _contentTypeProvider.TryGetContentType(path, out contentType) ? contentType : "application/octet-stream";
        }
    }
}
