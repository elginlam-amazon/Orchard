using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Core.Feeds.Rss
{
    public class Routes : IRouteProvider
    {
        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            var routeDescriptor = new RouteDescriptor
            {
                Priority = -5,
                Route = new MvcRoute(
                    "rss",
                    new RouteValueDictionary {
                        {"area", "Feeds"},
                        {"controller", "Feed"},
                        {"action", "Index"},
                        {"format", "rss"},
                    },
                    new RouteValueDictionary(),
                    new RouteValueDictionary {
                        {"area", "Feeds"}
                    })
            };

            routes.Add(routeDescriptor);
        }
    }
}