using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Orchard.Mvc.Extensions;
using Orchard.Mvc.Filters;

namespace Orchard.Users.Services
{

    /// <summary>
    /// This class is responsible for redirecting the user to the authentication page 
    /// of the current tenant.
    /// </summary>
    /// <remarks>
    /// <see cref="IAlwaysRunResultFilter"/> also runs for results produced by short-circuiting
    /// authorization filters, which replaces the MVC 5 authentication challenge hook.
    /// </remarks>
    public class AuthenticationRedirectionFilter : FilterProvider, IAlwaysRunResultFilter
    {
        public void OnResultExecuting(ResultExecutingContext filterContext)
        {
            if (filterContext.Result is ChallengeResult)
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary
                {
                    { "controller", "Account" },
                    { "action", "AccessDenied" },
                    { "area", "Orchard.Users"},
                    { "ReturnUrl", filterContext.HttpContext.Request.GetRawUrl() }
                });
            }
        }

        public void OnResultExecuted(ResultExecutedContext filterContext)
        {
        }
    }
}
