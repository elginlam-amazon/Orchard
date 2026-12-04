using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Dashboards
{
    public class Routes : IRouteProvider
    {
        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            var routeDescriptors = new[] {
                new RouteDescriptor {
                    Priority = -4,
                    Route = new MvcRoute(
                        "Admin",
                        new RouteValueDictionary {
                            {"area", "Orchard.Dashboards"},
                            {"controller", "Dashboard"},
                            {"action", "Display"}
                        },
                        new RouteValueDictionary(),
                        new RouteValueDictionary {
                            {"area", "Orchard.Dashboards"}
                        })
                },

                new RouteDescriptor {
                    Route = new MvcRoute(
                    "Admin/Dashboards/Settings",
                    new RouteValueDictionary {
                        {"area", "Orchard.Dashboards"},
                        {"controller", "Settings"},
                        {"action", "Index"}
                    },
                    new RouteValueDictionary(),
                    new RouteValueDictionary {
                        {"area", "Orchard.Dashboards"}
                    })
                },

                new RouteDescriptor {
                    Route = new MvcRoute(
                    "Admin/Dashboards/List",
                    new RouteValueDictionary {
                        {"area", "Orchard.Dashboards"},
                        {"controller", "Dashboard"},
                        {"action", "List"}
                    },
                    new RouteValueDictionary(),
                    new RouteValueDictionary {
                        {"area", "Orchard.Dashboards"}
                    })
                }
            };

            foreach (var routeDescriptor in routeDescriptors)
                routes.Add(routeDescriptor);
        }
    }
}