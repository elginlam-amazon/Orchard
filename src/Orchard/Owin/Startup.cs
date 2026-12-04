using Microsoft.AspNetCore.Builder;

namespace Orchard.Owin
{
    /// <summary>
    /// The entry point of the shell pipeline that doesn't really do anything on its own but is necessary for bootstrapping.
    /// </summary>
    /// <remarks>Also, startups are hip nowadays.</remarks>
    public class Startup
    {
        public void Configuration(IApplicationBuilder app)
        {
            app.Use((context, next) =>
            {
                context.Response.Headers["X-Generator"] = "Orchard";
                return next();
            });
        }
    }
}
