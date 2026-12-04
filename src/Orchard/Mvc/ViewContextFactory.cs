using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Orchard.Mvc
{
    /// <summary>
    /// Creates the MVC objects needed to render views and shapes outside of a controller action
    /// (e.g. when shapes are rendered from a background task or from a service).
    /// </summary>
    public static class ViewContextFactory
    {
        public static ViewContext Create(HttpContext httpContext, RouteData routeData = null, ViewDataDictionary viewData = null, TextWriter writer = null)
        {
            if (httpContext == null)
                throw new ArgumentNullException(nameof(httpContext));

            var actionContext = new ActionContext(httpContext, routeData ?? httpContext.GetRouteData() ?? new RouteData(), new ActionDescriptor());
            return Create(actionContext, viewData, writer);
        }

        public static ViewContext Create(ActionContext actionContext, ViewDataDictionary viewData = null, TextWriter writer = null)
        {
            var services = actionContext.HttpContext.RequestServices;
            var metadataProvider = services?.GetService<IModelMetadataProvider>() ?? new EmptyModelMetadataProvider();
            var tempDataFactory = services?.GetService<ITempDataDictionaryFactory>();
            var tempData = tempDataFactory != null
                ? tempDataFactory.GetTempData(actionContext.HttpContext)
                : new TempDataDictionary(actionContext.HttpContext, new NullTempDataProvider());

            return new ViewContext(
                actionContext,
                NullView.Instance,
                viewData ?? new ViewDataDictionary(metadataProvider, actionContext.ModelState),
                tempData,
                writer ?? TextWriter.Null,
                new HtmlHelperOptions());
        }

        /// <summary>
        /// Creates an HTML helper bound to a view context.
        /// </summary>
        public static IHtmlHelper CreateHtmlHelper(ViewContext viewContext, ViewDataDictionary viewData = null)
        {
            var services = viewContext.HttpContext.RequestServices
                ?? throw new InvalidOperationException("The request services are required to create an HTML helper.");

            if (viewData != null && viewData != viewContext.ViewData)
            {
                viewContext = new ViewContext(viewContext, viewContext.View, viewData, viewContext.Writer);
            }

            var htmlHelper = services.GetRequiredService<IHtmlHelper>();
            ((IViewContextAware)htmlHelper).Contextualize(viewContext);
            return htmlHelper;
        }

        /// <summary>
        /// Creates a URL helper for an action context.
        /// </summary>
        public static IUrlHelper CreateUrlHelper(ActionContext actionContext)
        {
            var factory = actionContext.HttpContext.RequestServices?.GetService<Microsoft.AspNetCore.Mvc.Routing.IUrlHelperFactory>();
            return factory != null ? factory.GetUrlHelper(actionContext) : new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(actionContext);
        }

        /// <summary>
        /// Renders a view to an HTML string, synchronously.
        /// </summary>
        public static IHtmlContent RenderView(IView view, ViewContext parentContext, ViewDataDictionary viewData)
        {
            using (var writer = new StringWriter())
            {
                var viewContext = new ViewContext(parentContext, view, viewData ?? parentContext.ViewData, writer);
                view.RenderAsync(viewContext).GetAwaiter().GetResult();
                return new HtmlString(writer.ToString());
            }
        }

        private class NullView : IView
        {
            public static readonly NullView Instance = new NullView();

            public string Path => string.Empty;

            public Task RenderAsync(ViewContext context)
            {
                return Task.CompletedTask;
            }
        }

        private class NullTempDataProvider : ITempDataProvider
        {
            public System.Collections.Generic.IDictionary<string, object> LoadTempData(HttpContext context)
            {
                return new System.Collections.Generic.Dictionary<string, object>();
            }

            public void SaveTempData(HttpContext context, System.Collections.Generic.IDictionary<string, object> values)
            {
            }
        }
    }
}
