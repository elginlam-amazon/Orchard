using Microsoft.AspNetCore.Routing;

namespace Orchard.Mvc.Routes
{
    public class RouteDescriptor
    {
        public string Name { get; set; }
        public int Priority { get; set; }
        public IRouter Route { get; set; }
        public SessionStateBehavior SessionState { get; set; }
    }

    public class HttpRouteDescriptor : RouteDescriptor
    {
        public string RouteTemplate { get; set; }
        public object Defaults { get; set; }
        public object Constraints { get; set; }
    }

    /// <summary>
    /// Session state requirement of a route or of an extension (see the SessionState field of module manifests).
    /// ASP.NET Core sessions are not tied to the request handler, so the value is informational.
    /// </summary>
    public enum SessionStateBehavior
    {
        Default = 0,
        Required = 1,
        ReadOnly = 2,
        Disabled = 3
    }
}
