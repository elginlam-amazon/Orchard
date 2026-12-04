using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;

namespace Orchard.Search
{
    public class Routes : IRouteProvider
    {

        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            var routeDescriptors = new[] {
                new RouteDescriptor {
                    Priority = 5,
                    Route = new MvcRoute("Search/ContentPicker",
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"},
                            {"controller", "ContentPicker"},
                            {"action", "Index"}
                        },
                        null,
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"}
                        })
                },
                new RouteDescriptor {
                    Priority = 5,
                    Route = new MvcRoute("Search/{searchIndex}",
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"},
                            {"controller", "Search"},
                            {"action", "Index"},
                            {"searchIndex", UrlParameter.Optional}
                        },
                        null,
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"}
                        })
                },
                new RouteDescriptor {
                    Priority = 5,
                    Route = new MvcRoute("Admin/Search/BlogSearch/{blogId}",
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"},
                            {"controller", "BlogSearch"},
                            {"action", "Index"},
                            {"blogId", UrlParameter.Optional}
                        },
                        null,
                        new RouteValueDictionary {
                            {"area", "Orchard.Search"}
                        })
                }
            };

            foreach (var routeDescriptor in routeDescriptors)
                routes.Add(routeDescriptor);
        }
    }
}
