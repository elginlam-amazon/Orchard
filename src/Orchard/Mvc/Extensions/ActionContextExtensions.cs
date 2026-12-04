using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace Orchard
{
    public static class ActionContextExtensions
    {
        /// <summary>
        /// Creates an action context (the request and its route data) for an HTTP context.
        /// </summary>
        public static ActionContext ToActionContext(this HttpContext httpContext)
        {
            return new ActionContext(httpContext, httpContext.GetRouteData() ?? new RouteData(), new ActionDescriptor());
        }
    }
}
