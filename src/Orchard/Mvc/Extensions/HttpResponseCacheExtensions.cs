using System;
using Microsoft.AspNetCore.Http;

namespace Orchard
{
    public static class HttpResponseCacheExtensions
    {
        /// <summary>
        /// Forces the browsers and proxies not to cache the response, and to reload it when needed
        /// (Expires in the past, no-cache, no-store and revalidation for all caches).
        /// </summary>
        public static void DisableCaching(this HttpResponse response)
        {
            if (response.HasStarted)
                return;

            response.Headers.Expires = DateTime.UtcNow.AddDays(-1).ToString("R");
            response.Headers.CacheControl = "no-cache, no-store, must-revalidate, proxy-revalidate";
            response.Headers.Pragma = "no-cache";
        }
    }
}
