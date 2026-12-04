using Autofac;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Orchard
{
    public static class WorkContextExtensions
    {
        /// <summary>
        /// Key used to store the tenant's <see cref="IWorkContextAccessor"/> in the route data tokens and in the request items.
        /// </summary>
        public const string WorkContextAccessorKey = "IWorkContextAccessor";

        public static WorkContext GetContext(this IWorkContextAccessor workContextAccessor, ActionContext actionContext)
        {
            return workContextAccessor.GetContext(actionContext.HttpContext);
        }

        public static WorkContext GetLogicalContext(this IWorkContextAccessor workContextAccessor)
        {
            var wca = workContextAccessor as ILogicalWorkContextAccessor;
            return wca != null ? wca.GetLogicalContext() : null;
        }

        /// <summary>
        /// Gets the work context of the request represented by an action, controller or view context.
        /// </summary>
        public static WorkContext GetWorkContext(this ActionContext actionContext)
        {
            if (actionContext == null)
                return null;

            var workContextAccessor = FindWorkContextAccessor(actionContext.RouteData);
            if (workContextAccessor != null)
                return workContextAccessor.GetContext(actionContext.HttpContext);

            return GetWorkContext(actionContext.HttpContext);
        }

        /// <summary>
        /// Gets the work context of the request.
        /// </summary>
        public static WorkContext GetWorkContext(this HttpContext httpContext)
        {
            if (httpContext == null)
                return null;

            var workContextAccessor = httpContext.Items.TryGetValue(WorkContextAccessorKey, out var value) ? value as IWorkContextAccessor : null;
            if (workContextAccessor == null)
                workContextAccessor = FindWorkContextAccessor(httpContext.GetRouteData());

            return workContextAccessor != null ? workContextAccessor.GetContext(httpContext) : null;
        }

        private static IWorkContextAccessor FindWorkContextAccessor(RouteData routeData)
        {
            if (routeData == null || routeData.DataTokens == null)
                return null;

            object workContextValue;
            if (!routeData.DataTokens.TryGetValue(WorkContextAccessorKey, out workContextValue))
                return null;

            return workContextValue as IWorkContextAccessor;
        }

        public static IWorkContextScope CreateWorkContextScope(this ILifetimeScope lifetimeScope, HttpContext httpContext)
        {
            return lifetimeScope.Resolve<IWorkContextAccessor>().CreateWorkContextScope(httpContext);
        }

        public static IWorkContextScope CreateWorkContextScope(this ILifetimeScope lifetimeScope)
        {
            return lifetimeScope.Resolve<IWorkContextAccessor>().CreateWorkContextScope();
        }
    }
}
