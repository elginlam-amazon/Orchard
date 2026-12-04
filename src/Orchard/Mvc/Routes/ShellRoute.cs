using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Orchard.Environment;
using Orchard.Environment.Configuration;
using Orchard.Mvc.Extensions;

namespace Orchard.Mvc.Routes
{
    /// <summary>
    /// Wraps a route of a shell: the route only matches requests of the shell, honors the tenant URL prefix
    /// and executes the matched handler within a work context scope of the shell.
    /// </summary>
    public class ShellRoute : IRouter, IRouteWithArea
    {
        /// <summary>
        /// Request item holding the handler that the shell pipeline (<see cref="Orchard.Owin.OrchardMiddleware"/>) must execute.
        /// </summary>
        public const string HandlerKey = "orchard.Handler";

        private readonly IRouter _route;
        private readonly ShellSettings _shellSettings;
        private readonly IWorkContextAccessor _workContextAccessor;
        private readonly IRunningShellTable _runningShellTable;
        private readonly RequestDelegate _pipeline;
        private readonly UrlPrefix _urlPrefix;

        public ShellRoute(IRouter route, ShellSettings shellSettings, IWorkContextAccessor workContextAccessor, IRunningShellTable runningShellTable, RequestDelegate pipeline)
        {
            _route = route;
            _shellSettings = shellSettings;
            _runningShellTable = runningShellTable;
            _pipeline = pipeline;
            _workContextAccessor = workContextAccessor;
            if (!string.IsNullOrEmpty(_shellSettings.RequestUrlPrefix))
                _urlPrefix = new UrlPrefix(_shellSettings.RequestUrlPrefix);

            Area = route.GetAreaName();
        }

        public SessionStateBehavior SessionState { get; set; }

        public string ShellSettingsName => _shellSettings.Name;
        public string Area { get; private set; }
        public bool IsHttpRoute { get; set; }

        public async Task RouteAsync(RouteContext context)
        {
            var httpContext = context.HttpContext;

            // locate appropriate shell settings for request
            var settings = _runningShellTable.Match(httpContext);

            // only proceed if there was a match, and it was for this client
            if (settings == null || settings.Name != _shellSettings.Name)
                return;

            var request = httpContext.Request;
            var originalPath = request.Path;
            if (_urlPrefix != null)
            {
                var adjustedPath = _urlPrefix.RemoveLeadingSegments(originalPath.Value ?? "/");
                if (!adjustedPath.StartsWith("/"))
                    adjustedPath = "/" + adjustedPath;
                request.Path = new PathString(adjustedPath);
            }

            try
            {
                await _route.RouteAsync(context);
            }
            finally
            {
                request.Path = originalPath;
            }

            if (context.Handler == null)
                return;

            context.RouteData.DataTokens[WorkContextExtensions.WorkContextAccessorKey] = _workContextAccessor;

            if (IsHttpRoute)
            {
                context.RouteData.Values[WorkContextExtensions.WorkContextAccessorKey] = _workContextAccessor;
            }

            var handler = context.Handler;
            context.Handler = async ctx =>
            {
                ctx.Items[WorkContextExtensions.WorkContextAccessorKey] = _workContextAccessor;

                using (_workContextAccessor.CreateWorkContextScope(ctx))
                {
                    if (_pipeline == null)
                    {
                        await handler(ctx);
                    }
                    else
                    {
                        ctx.Items[HandlerKey] = handler;
                        await _pipeline(ctx);
                    }
                }
            };
        }

        public VirtualPathData GetVirtualPath(VirtualPathContext context)
        {
            // only if MVC or WebApi match for this route
            object httpRouteValue;
            if (context.Values.TryGetValue("httproute", out httpRouteValue))
            {
                if (httpRouteValue is bool && (bool)httpRouteValue != IsHttpRoute)
                {
                    return null;
                }
            }

            // locate appropriate shell settings for request
            var settings = _runningShellTable.Match(context.HttpContext);

            // only proceed if there was a match, and it was for this client
            if (settings == null || settings.Name != _shellSettings.Name)
                return null;

            var virtualPath = _route.GetVirtualPath(context);
            if (virtualPath == null)
                return null;

            if (_urlPrefix != null)
                virtualPath.VirtualPath = _urlPrefix.PrependLeadingSegments(virtualPath.VirtualPath);

            return virtualPath;
        }
    }
}
