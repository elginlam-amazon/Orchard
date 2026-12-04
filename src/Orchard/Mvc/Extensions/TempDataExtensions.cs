using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Orchard
{
    public static class TempDataExtensions
    {
        /// <summary>
        /// Returns the temp data of the request (the same instance as the temp data of the controllers and views).
        /// </summary>
        public static ITempDataDictionary GetTempData(this HttpContext httpContext)
        {
            return httpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(httpContext);
        }
    }
}
