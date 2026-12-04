using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;
using Orchard.OpenId.Services;

namespace Orchard.Azure.Authentication
{
    public class OpenIdRoutes : IRouteProvider
    {
        private readonly IEnumerable<IOpenIdProvider> _openIdProviders;

        public OpenIdRoutes(IEnumerable<IOpenIdProvider> openIdProviders)
        {
            _openIdProviders = openIdProviders;
        }

        public void GetRoutes(ICollection<RouteDescriptor> routes)
        {
            if (IsAnyProviderSettingsValid() == false)
                return;

            var routeDescriptors = new[] {
                new RouteDescriptor {
                    Priority = 11,
                    Route = new MvcRoute(
                        "Users/Account/Challenge/{openIdProvider}",
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"},
                            {"action", "Challenge"}
                        },
                        new RouteValueDictionary(),
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"},
                            {"action", "Challenge"}
                        })
                },
                new RouteDescriptor {
                    Priority = 10,
                    Route = new MvcRoute(
                        "Users/Account/{action}",
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"}
                        },
                        new RouteValueDictionary(),
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"}
                        })
                },
                new RouteDescriptor {
                    Priority = 10,
                    Route = new MvcRoute(
                        "Authentication/Error/",
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"},
                            { "action", "Error" }
                        },
                        new RouteValueDictionary(),
                        new RouteValueDictionary {
                            {"area", "Orchard.OpenId"},
                            {"controller", "Account"},
                            { "action", "Error" }
                        })
                }
            };

            foreach (var routeDescriptor in routeDescriptors)
            {
                routes.Add(routeDescriptor);
            }
        }

        private bool IsAnyProviderSettingsValid()
        {
            return _openIdProviders.Any(provider => provider.IsValid);
        }
    }
}