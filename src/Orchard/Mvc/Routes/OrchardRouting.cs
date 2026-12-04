using Microsoft.AspNetCore.Routing;

namespace Orchard.Mvc.Routes
{
    /// <summary>
    /// Application wide routing services captured when the ASP.NET Core pipeline is configured.
    /// </summary>
    public static class OrchardRouting
    {
        /// <summary>
        /// The router that executes MVC actions (the default handler of the MVC route builder).
        /// </summary>
        public static IRouter DefaultHandler { get; set; }

        /// <summary>
        /// Resolver used for inline route constraints when no request services are available (e.g. background tasks).
        /// </summary>
        public static IInlineConstraintResolver ConstraintResolver { get; set; }
    }
}
