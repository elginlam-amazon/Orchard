using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;

namespace Orchard.Mvc.ViewEngines.ThemeAwareness
{
    /// <summary>
    /// Application wide view engine forwarding the view lookups to the theme aware view engine of the current shell.
    /// </summary>
    public class ThemeAwareViewEngineShim : IViewEngine
    {
        public ViewEngineResult FindView(ActionContext context, string viewName, bool isMainPage)
        {
            return Forward(
                context,
                dve => isMainPage
                    ? dve.FindView(context, viewName, false /*useDeepPaths*/)
                    : dve.FindPartialView(context, viewName, false /*useDeepPaths*/),
                () => ViewEngineResult.NotFound(viewName, Enumerable.Empty<string>()));
        }

        public ViewEngineResult GetView(string executingFilePath, string viewPath, bool isMainPage)
        {
            // Paths are resolved by the Razor view engine.
            return ViewEngineResult.NotFound(viewPath, Enumerable.Empty<string>());
        }

        static TResult Forward<TResult>(ActionContext actionContext, Func<IThemeAwareViewEngine, TResult> forwardAction, Func<TResult> defaultAction)
        {
            var workContext = actionContext.GetWorkContext();
            if (workContext != null)
            {
                IThemeAwareViewEngine displayViewEngine;
                if (workContext.TryResolve(out displayViewEngine) && displayViewEngine != null)
                {
                    return forwardAction(displayViewEngine);
                }
            }
            return defaultAction();
        }
    }
}
