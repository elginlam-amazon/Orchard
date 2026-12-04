using System.Globalization;
using Microsoft.AspNetCore.Http;
using Orchard.Environment.Extensions;
using Orchard.Localization.Services;
using Orchard.UI.Admin;

using Microsoft.AspNetCore.Routing;
namespace Orchard.Localization.Selectors
{
    [OrchardFeature("Orchard.Localization.CultureSelector")]
    public class RouteCultureSelector : ICultureSelector
    {
        public CultureSelectorResult GetCulture(HttpContext context)
        {
            if (context == null || AdminFilter.IsApplied(context)) return null;

            // Attempt to determine culture by route.
            // This normally happens when you are using non standard pages that are not content items
            // {culture}/foo or ?culture={culture}
            var routeCulture = context.HttpContext.GetRouteData().Values["culture"] ??
                context.Request.HttpContext.Request.GetParam("culture");
            if (routeCulture != null && !string.IsNullOrWhiteSpace(routeCulture.ToString()))
            {
                try
                {
                    var culture = CultureInfo.GetCultureInfo(routeCulture.ToString());
                    return new CultureSelectorResult { Priority = -3, CultureName = culture.Name };
                }
                catch { }
            }

            return null;
        }
    }
}