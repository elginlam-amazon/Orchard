using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.DependencyInjection;
using Orchard.Environment.Descriptor.Models;
using Orchard.Environment.Extensions;
using Orchard.Environment.Extensions.Models;
using Orchard.Logging;
using Orchard.Mvc.Extensions;

namespace Orchard.Mvc.ViewEngines.ThemeAwareness
{
    public interface IThemeAwareViewEngine : IDependency
    {
        ViewEngineResult FindPartialView(ActionContext actionContext, string partialViewName, bool useDeepPaths);
        ViewEngineResult FindView(ActionContext actionContext, string viewName, bool useDeepPaths);
    }

    /// <summary>
    /// Locates the views of the current theme, of its base themes and of the enabled modules,
    /// using the Razor view engine of ASP.NET Core to load them.
    /// </summary>
    public class ThemeAwareViewEngine : IThemeAwareViewEngine
    {
        private readonly WorkContext _workContext;
        private readonly IExtensionManager _extensionManager;
        private readonly ShellDescriptor _shellDescriptor;

        public ThemeAwareViewEngine(
            WorkContext workContext,
            IExtensionManager extensionManager,
            ShellDescriptor shellDescriptor)
        {
            _workContext = workContext;
            _extensionManager = extensionManager;
            _shellDescriptor = shellDescriptor;

            Logger = NullLogger.Instance;
        }

        public ILogger Logger { get; set; }

        public ViewEngineResult FindPartialView(ActionContext actionContext, string partialViewName, bool useDeepPaths)
        {
            return Find(actionContext, partialViewName, isPartial: true, isMainPage: false);
        }

        public ViewEngineResult FindView(ActionContext actionContext, string viewName, bool useDeepPaths)
        {
            return Find(actionContext, viewName, isPartial: false, isMainPage: true);
        }

        private ViewEngineResult Find(ActionContext actionContext, string viewName, bool isPartial, bool isMainPage)
        {
            var razorViewEngine = actionContext.HttpContext.RequestServices?.GetService<IRazorViewEngine>();
            if (razorViewEngine == null)
            {
                return ViewEngineResult.NotFound(viewName, Enumerable.Empty<string>());
            }

            IEnumerable<string> candidates;
            if (viewName.StartsWith("/") || viewName.StartsWith("~"))
            {
                candidates = new[] { viewName };
            }
            else if (_workContext.CurrentTheme != null)
            {
                var controllerName = actionContext.RouteData.Values.TryGetValue("controller", out var controller) ? Convert.ToString(controller) : null;
                var areaName = actionContext.RouteData.GetAreaName();
                candidates = GetLocations(_workContext.CurrentTheme, isPartial)
                    .Where(format => (controllerName != null || !format.Contains("{1}")) && (!string.IsNullOrEmpty(areaName) || !format.Contains("{2}")))
                    .Select(format => string.Format(format, viewName, controllerName, areaName));
            }
            else
            {
                candidates = Enumerable.Empty<string>();
            }

            var searchedLocations = new List<string>();
            foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var result = razorViewEngine.GetView(executingFilePath: null, viewPath: candidate, isMainPage: isMainPage);
                if (result.Success)
                {
                    return ViewEngineResult.Found(viewName, result.View);
                }

                searchedLocations.Add(candidate);
            }

            return ViewEngineResult.NotFound(viewName, searchedLocations);
        }

        /// <summary>
        /// Returns the view location formats ({0}: view name, {1}: controller name, {2}: area name).
        /// The order for searching for views is:
        /// 1. Current "theme"
        /// 2. Base themes of the current theme (in "base" order)
        /// 3. Active features from modules in dependency order
        /// </summary>
        private IEnumerable<string> GetLocations(ExtensionDescriptor theme, bool isPartial)
        {
            // 1. current theme, 2. base themes. Themes only provide partial views (the layout is a shape).
            if (isPartial)
            {
                foreach (var themeDescriptor in new[] { theme }.Concat(GetBaseThemes(theme)))
                {
                    var themeLocation = themeDescriptor.Location + "/" + themeDescriptor.Id;
                    yield return themeLocation + "/Views/{2}/{1}/{0}.cshtml";
                    yield return themeLocation + "/Views/{0}.cshtml";
                    yield return themeLocation + "/Views/{1}/{0}.cshtml";
                }
            }

            // 3. Active features from modules in dependency order
            var enabledModules = _extensionManager.EnabledFeatures(_shellDescriptor)
                .Reverse()  // reverse from (C <= B <= A) to (A => B => C)
                .Where(fd => DefaultExtensionTypes.IsModule(fd.Extension.ExtensionType))
                .ToList();

            var moduleLocations = enabledModules
                .Select(fd => fd.Extension.Location)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var location in moduleLocations)
            {
                yield return location + "/{2}/Views/{1}/{0}.cshtml";
            }

            var moduleVirtualPaths = enabledModules
                .Select(fd => fd.Extension.VirtualPath)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var virtualPath in moduleVirtualPaths)
            {
                yield return virtualPath + "/Views/{0}.cshtml";
            }

            yield return "~/Views/{1}/{0}.cshtml";
            yield return "~/Views/{0}.cshtml";
        }

        private IEnumerable<ExtensionDescriptor> GetBaseThemes(ExtensionDescriptor themeExtension)
        {
            if (themeExtension.Id.Equals("TheAdmin", StringComparison.OrdinalIgnoreCase))
            {
                // Special case: conceptually, the base themes of "TheAdmin" is the list of all
                // enabled themes. This is so that any enabled theme can have controller/action/views
                // in the Admin of the site.
                return _extensionManager
                    .EnabledFeatures(_shellDescriptor)
                    .Reverse()  // reverse from (C <= B <= A) to (A => B => C)
                    .Select(fd => fd.Extension)
                    .Where(fd => DefaultExtensionTypes.IsTheme(fd.ExtensionType));
            }
            else
            {
                var availableFeatures = _extensionManager.AvailableFeatures();
                var list = new List<ExtensionDescriptor>();
                while (true)
                {
                    if (themeExtension == null)
                        break;

                    if (string.IsNullOrEmpty(themeExtension.BaseTheme))
                        break;

                    var baseFeature = availableFeatures.FirstOrDefault(fd => fd.Id == themeExtension.BaseTheme);
                    if (baseFeature == null)
                    {
                        Logger.Error("Base theme '{0}' of theme '{1}' not found in list of features", themeExtension.BaseTheme, themeExtension.Id);
                        break;
                    }

                    // Protect against potential infinite loop
                    if (list.Contains(baseFeature.Extension))
                    {
                        Logger.Error("Base theme '{0}' of theme '{1}' ignored, as it seems there is recursion in base themes", themeExtension.BaseTheme, themeExtension.Id);
                        break;
                    }

                    list.Add(baseFeature.Extension);

                    themeExtension = baseFeature.Extension;
                }
                return list;
            }
        }
    }
}
