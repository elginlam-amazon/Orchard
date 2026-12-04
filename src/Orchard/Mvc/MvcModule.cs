using System;
using Autofac;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Routes;
using Orchard.Settings;

namespace Orchard.Mvc
{
    public class MvcModule : Module
    {
        public const string IsBackgroundHttpContextKey = "IsBackgroundHttpContext";

        protected override void Load(ContainerBuilder moduleBuilder)
        {
            moduleBuilder.Register(HttpContextFactory).As<HttpContext>().InstancePerDependency();
            moduleBuilder.Register(ActionContextFactory).As<ActionContext>().InstancePerDependency();
            moduleBuilder.Register(UrlHelperFactory).As<IUrlHelper>().InstancePerDependency();
        }

        static HttpContext HttpContextFactory(IComponentContext context)
        {
            var httpContext = context.Resolve<IHttpContextAccessor>().Current();
            if (httpContext != null)
                return httpContext;

            var siteService = context.Resolve<ISiteService>();

            // Wrapping the code accessing the SiteSettings in a function that will be executed later,
            // so that the site settings are only loaded when the request of the stand-in context is accessed.
            var baseUrl = new Func<string>(() =>
            {
                var s = siteService.GetSiteSettings().BaseUrl;

                // When Setup is running from the command line, no BaseUrl exists yet.
                return string.IsNullOrEmpty(s) ? "http://localhost" : s;
            });

            return CreateBackgroundHttpContext(baseUrl(), context.ResolveOptional<IServiceProvider>());
        }

        static ActionContext ActionContextFactory(IComponentContext context)
        {
            var httpContext = HttpContextFactory(context);

            var routeData = httpContext.GetRouteData() ?? new RouteData();
            if (routeData.Routers.Count == 0)
            {
                // Background contexts are not routed: use the published routes to generate URLs.
                routeData.Routers.Add(context.Resolve<OrchardRouteCollection>());
            }

            return new ActionContext(httpContext, routeData, new ActionDescriptor());
        }

        static IUrlHelper UrlHelperFactory(IComponentContext context)
        {
            return ViewContextFactory.CreateUrlHelper(context.Resolve<ActionContext>());
        }

        /// <summary>
        /// Creates a stand-in context for background tasks, based on the base URL of the site.
        /// </summary>
        public static HttpContext CreateBackgroundHttpContext(string baseUrl, IServiceProvider requestServices = null)
        {
            var uri = new Uri(string.IsNullOrEmpty(baseUrl) ? "http://localhost" : baseUrl);
            var httpContext = new DefaultHttpContext();

            httpContext.Items[IsBackgroundHttpContextKey] = true;
            httpContext.Request.Scheme = uri.Scheme;
            httpContext.Request.Host = uri.IsDefaultPort ? new HostString(uri.Host) : new HostString(uri.Host, uri.Port);
            httpContext.Request.PathBase = new PathString(uri.AbsolutePath.TrimEnd('/'));
            httpContext.Request.Path = new PathString("/");
            httpContext.Request.Method = "";
            httpContext.Request.Headers.UserAgent = "Placeholder";
            httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            httpContext.Connection.LocalIpAddress = System.Net.IPAddress.Loopback;

            if (requestServices != null)
                httpContext.RequestServices = requestServices;

            return httpContext;
        }
    }
}
