using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Core.Reports
{
    public class Routes : IRouteProvider
    {
        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            var routeDescriptor = new RouteDescriptor
            {
                Priority = -5,
                Route = new MvcRoute(
                    "Admin/Reports",
                    new RouteValueDictionary {
                        {"area", "Reports"},
                        {"controller", "Admin"},
                        {"action", "Index"}
                    },
                    new RouteValueDictionary(),
                    new RouteValueDictionary {
                        {"area", "Reports"}
                    })
            };

            routes.Add(routeDescriptor);
        }
    }
}