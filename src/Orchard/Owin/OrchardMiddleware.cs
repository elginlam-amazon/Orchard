using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Orchard.Mvc.Routes;

namespace Orchard.Owin
{
    /// <summary>
    /// A special middleware that is executed last in the shell pipeline and runs the non-middleware part of the request
    /// (the handler selected by the routes of the shell).
    /// </summary>
    public static class OrchardMiddleware
    {
        public static IApplicationBuilder UseOrchard(this IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                var handler = context.Items.TryGetValue(ShellRoute.HandlerKey, out var value) ? value as RequestDelegate : null;

                if (handler == null)
                {
                    throw new ArgumentException("orchard.Handler can't be null");
                }

                await handler(context);
            });

            return app;
        }
    }
}
