using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Orchard.WarmupStarter
{
    public static class WarmupUtility
    {
        public static readonly string WarmupFilesPath = "~/App_Data/Warmup/";

        /// <summary>
        /// Serves the warmup copy of the requested url, if any. Returns true when the request has been served.
        /// </summary>
        public static async Task<bool> TryServeWarmupCopy(HttpContext context, IWebHostEnvironment environment)
        {
            // use the url as it was requested by the client
            // the real url might be different if it has been translated (proxy, load balancing, ...)
            var url = ToUrlString(context.Request);
            var virtualFileCopy = EncodeUrl(url.Trim('/'));
            var localCopy = Path.Combine(environment.ContentRootPath, "App_Data", "Warmup", virtualFileCopy);

            if (!File.Exists(localCopy))
                return false;

            // result should not be cached, even on proxies
            var response = context.Response;
            response.Headers["Expires"] = DateTime.UtcNow.AddDays(-1).ToString("R");
            response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate, proxy-revalidate";
            response.Headers["Pragma"] = "no-cache";

            await response.SendFileAsync(localCopy);
            return true;
        }

        /// <summary>
        /// Returns true when the request targets an existing static file, which can be served during the warmup.
        /// </summary>
        public static bool IsStaticFile(HttpContext context, IWebHostEnvironment environment)
        {
            var path = context.Request.Path.Value;
            if (string.IsNullOrEmpty(path) || path == "/")
                return false;

            var physicalPath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            return physicalPath.StartsWith(environment.ContentRootPath, StringComparison.OrdinalIgnoreCase) && File.Exists(physicalPath);
        }

        public static string ToUrlString(HttpRequest request)
        {
            return string.Format("{0}://{1}{2}{3}{4}", request.Scheme, request.Host.Value, request.PathBase.Value, request.Path.Value, request.QueryString.Value);
        }

        public static string EncodeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("url can't be empty");
            }

            var sb = new StringBuilder();
            foreach (var c in url.ToLowerInvariant())
            {
                // only accept alphanumeric chars
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                }
                // otherwise encode them in UTF8
                else
                {
                    sb.Append("_");
                    foreach (var b in Encoding.UTF8.GetBytes(new[] { c }))
                    {
                        sb.Append(b.ToString("X"));
                    }
                }
            }

            return sb.ToString();
        }
    }
}
