using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Core.Dashboard
{
    public class Routes : IRouteProvider
    {
        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            var routeDescriptor = new RouteDescriptor
            {
                Priority = -5,
                Route = new MvcRoute(
                    "Admin",
                    new RouteValueDictionary {
                        {"area", "Dashboard"},
                        {"controller", "admin"},
                        {"action", "index"}
                    },
                    new RouteValueDictionary(),
                    new RouteValueDictionary {
                        {"area", "Dashboard"}
                    })
            };

            routes.Add(routeDescriptor);
        }
    }
}