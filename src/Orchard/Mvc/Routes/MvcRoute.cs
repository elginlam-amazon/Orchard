using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Orchard.Mvc.Routes
{
    /// <summary>
    /// A conventional MVC route (URL template, defaults, constraints and data tokens) handled by ASP.NET Core MVC.
    /// The underlying <see cref="Route"/> is created on first use, when the request services needed to resolve
    /// inline constraints are available.
    /// </summary>
    public class MvcRoute : IRouter, IRouteWithArea
    {
        private readonly object _syncLock = new object();
        private readonly IRouter _target;
        private Route _route;
        private Route _lookupRoute;

        public MvcRoute(string url, RouteValueDictionary defaults)
            : this(url, defaults, null, null, null)
        {
        }

        public MvcRoute(string url, RouteValueDictionary defaults, RouteValueDictionary constraints)
            : this(url, defaults, constraints, null, null)
        {
        }

        public MvcRoute(string url, RouteValueDictionary defaults, RouteValueDictionary constraints, RouteValueDictionary dataTokens)
            : this(url, defaults, constraints, dataTokens, null)
        {
        }

        public MvcRoute(string url, RouteValueDictionary defaults, RouteValueDictionary constraints, RouteValueDictionary dataTokens, IRouter target)
        {
            Url = url;
            Defaults = defaults ?? new RouteValueDictionary();
            Constraints = constraints ?? new RouteValueDictionary();
            DataTokens = dataTokens ?? new RouteValueDictionary();
            _target = target;
        }

        public string Name { get; set; }
        public string Url { get; private set; }
        public RouteValueDictionary Defaults { get; private set; }
        public RouteValueDictionary Constraints { get; private set; }
        public RouteValueDictionary DataTokens { get; private set; }

        public string Area => DataTokens.TryGetValue("area", out var area) ? area as string : null;

        public Task RouteAsync(RouteContext context)
        {
            return GetRoute(context.HttpContext.RequestServices).RouteAsync(context);
        }

        public VirtualPathData GetVirtualPath(VirtualPathContext context)
        {
            return GetRoute(context.HttpContext.RequestServices).GetVirtualPath(context);
        }

        /// <summary>
        /// Returns the route values of a request path when it matches the URL template and the constraints of the route,
        /// without executing the route handler.
        /// </summary>
        public RouteValueDictionary MatchPath(HttpContext httpContext, string path)
        {
            if (_lookupRoute == null)
            {
                lock (_syncLock)
                {
                    if (_lookupRoute == null)
                        _lookupRoute = CreateRoute(new MatchCapturingRouter(), httpContext.RequestServices);
                }
            }

            var originalPath = httpContext.Request.Path;
            httpContext.Request.Path = new PathString("/" + (path ?? "").TrimStart('/'));
            try
            {
                var routeContext = new RouteContext(httpContext);
                _lookupRoute.RouteAsync(routeContext).GetAwaiter().GetResult();
                return routeContext.Handler != null ? new RouteValueDictionary(routeContext.RouteData.Values) : null;
            }
            finally
            {
                httpContext.Request.Path = originalPath;
            }
        }

        private Route GetRoute(IServiceProvider services)
        {
            if (_route != null)
                return _route;

            lock (_syncLock)
            {
                if (_route == null)
                {
                    var target = _target ?? OrchardRouting.DefaultHandler;
                    if (target == null)
                        throw new InvalidOperationException("The MVC route handler has not been initialized. Make sure UseOrchard() has been called on the application builder.");

                    _route = CreateRoute(target, services);
                }
            }

            return _route;
        }

        private Route CreateRoute(IRouter target, IServiceProvider services)
        {
            var constraintResolver = services?.GetService<IInlineConstraintResolver>() ?? OrchardRouting.ConstraintResolver;
            if (constraintResolver == null)
                throw new InvalidOperationException("No inline constraint resolver is available to create the route '" + Url + "'.");

            return new Route(
                target,
                Name,
                Url,
                Defaults,
                new Dictionary<string, object>(Constraints, StringComparer.OrdinalIgnoreCase),
                DataTokens,
                constraintResolver);
        }

        /// <summary>
        /// Route target accepting any match, used to read the route values of a path.
        /// </summary>
        private class MatchCapturingRouter : IRouter
        {
            public Task RouteAsync(RouteContext context)
            {
                context.Handler = httpContext => Task.CompletedTask;
                return Task.CompletedTask;
            }

            public VirtualPathData GetVirtualPath(VirtualPathContext context)
            {
                return null;
            }
        }
    }
}
