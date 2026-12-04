using Microsoft.AspNetCore.Http;

namespace Orchard.Mvc.Extensions
{
    public static class HttpContextExtensions
    {
        /// <summary>
        /// Returns true when the context is missing or is the stand-in context created for background work.
        /// </summary>
        public static bool IsBackgroundContext(this HttpContext httpContext)
        {
            return HttpContextAccessor.IsBackgroundHttpContext(httpContext);
        }

        public static bool IsBackgroundHttpContext(this HttpContext httpContext)
        {
            return HttpContextAccessor.IsBackgroundHttpContext(httpContext);
        }
    }
}
