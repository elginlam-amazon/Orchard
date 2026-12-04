using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Mvc.Extensions
{
    public static class RouteExtensions
    {
        public static string GetAreaName(this IRouter route)
        {
            if (route is IRouteWithArea routeWithArea)
            {
                return routeWithArea.Area;
            }

            if (route is RouteBase castRoute && castRoute.DataTokens != null)
            {
                return castRoute.DataTokens.TryGetValue("area", out var area) ? area as string : null;
            }

            return null;
        }

        public static string GetAreaName(this RouteData routeData)
        {
            if (routeData == null)
                return null;

            if (routeData.DataTokens.TryGetValue("area", out object area) && area is string areaName)
                return areaName;

            if (routeData.Values.TryGetValue("area", out area) && area is string areaValue)
                return areaValue;

            foreach (var router in routeData.Routers)
            {
                var routerArea = router.GetAreaName();
                if (!string.IsNullOrEmpty(routerArea))
                    return routerArea;
            }

            return null;
        }

        public static string ToRouteString(this RouteValueDictionary route) =>
            string.Join("/", route["Area"], route["Controller"], route["Action"]);
    }
}
