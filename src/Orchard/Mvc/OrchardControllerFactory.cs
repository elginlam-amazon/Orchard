using System;
using Autofac;
using Autofac.Core;
using Autofac.Features.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Orchard.Mvc.Extensions;

namespace Orchard.Mvc
{
    /// <summary>
    /// Activates controllers using the container of the current work context, based their areas and names.
    /// </summary>
    public class OrchardControllerFactory : IControllerActivator
    {
        /// <summary>
        /// Tries to resolve an instance for the controller associated with a given service key for the work context scope.
        /// </summary>
        /// <typeparam name="T">The type of the controller.</typeparam>
        /// <param name="workContext">The work context.</param>
        /// <param name="serviceKey">The service key for the controller.</param>
        /// <param name="instance">The controller instance.</param>
        /// <returns>True if the controller was resolved; false otherwise.</returns>
        protected bool TryResolve<T>(WorkContext workContext, object serviceKey, out T instance)
        {
            if (workContext != null && serviceKey != null)
            {
                var key = new Autofac.Core.KeyedService(serviceKey, typeof(T));
                object value;
                if (workContext.Resolve<ILifetimeScope>().TryResolveService(key, out value))
                {
                    instance = (T)value;
                    return true;
                }
            }

            instance = default(T);
            return false;
        }

        /// <summary>
        /// Returns the controller type based on the name of both the controller and area.
        /// </summary>
        /// <param name="actionContext">The action context from where to fetch the route data containing the area.</param>
        /// <param name="controllerName">The controller name.</param>
        /// <returns>The controller type.</returns>
        /// <example>ControllerName: Item, Area: Containers would return the type for the ItemController class.</example>
        public virtual Type GetControllerType(ActionContext actionContext, string controllerName)
        {
            var routeData = actionContext.RouteData;

            // Determine the area name for the request, and fall back to stock orchard controllers
            var areaName = routeData.GetAreaName();

            // Service name pattern matches the identification strategy
            var serviceKey = (areaName + "/" + controllerName).ToLowerInvariant();

            // Now that the request container is known - try to resolve the controller information
            Meta<Lazy<Controller>> info;
            var workContext = actionContext.GetWorkContext();
            if (TryResolve(workContext, serviceKey, out info))
            {
                return (Type)info.Metadata["ControllerType"];
            }

            Meta<Lazy<ControllerBase>> apiInfo;
            if (TryResolve(workContext, serviceKey, out apiInfo))
            {
                return (Type)apiInfo.Metadata["ControllerType"];
            }

            return null;
        }

        /// <summary>
        /// Returns an instance of the controller registered for the area and name of the controller.
        /// </summary>
        public virtual object CreateController(ActionContext actionContext, string controllerName)
        {
            var controllerType = GetControllerType(actionContext, controllerName);
            return controllerType == null ? null : GetControllerInstance(actionContext, controllerType);
        }

        /// <summary>
        /// Returns an instance of the controller.
        /// </summary>
        /// <param name="actionContext">The action context from where to fetch the route data containing the area.</param>
        /// <param name="controllerType">The controller type.</param>
        /// <returns>An instance of the controller if it's type is registered; a new instance if otherwise.</returns>
        protected virtual object GetControllerInstance(ActionContext actionContext, Type controllerType)
        {
            var workContext = actionContext.GetWorkContext();

            Controller controller;
            if (TryResolve(workContext, controllerType, out controller))
            {
                return controller;
            }

            ControllerBase apiController;
            if (TryResolve(workContext, controllerType, out apiController))
            {
                return apiController;
            }

            // fall back to the MVC activation rules
            var services = actionContext.HttpContext.RequestServices;
            return services != null
                ? ActivatorUtilities.CreateInstance(services, controllerType)
                : Activator.CreateInstance(controllerType);
        }

        public object Create(ControllerContext controllerContext)
        {
            if (controllerContext == null)
                throw new ArgumentNullException(nameof(controllerContext));

            var controllerType = controllerContext.ActionDescriptor.ControllerTypeInfo.AsType();

            // A controller registered with the same area and name replaces the controller selected by MVC
            // when it can execute the selected action.
            var registeredType = GetControllerType(controllerContext, controllerContext.ActionDescriptor.ControllerName);
            if (registeredType != null && controllerType.IsAssignableFrom(registeredType))
            {
                controllerType = registeredType;
            }

            var controller = GetControllerInstance(controllerContext, controllerType);

            // controllers created by the MVC activator need their context
            if (controller is ControllerBase controllerBase && controllerBase.ControllerContext != controllerContext)
            {
                controllerBase.ControllerContext = controllerContext;
            }

            return controller;
        }

        public void Release(ControllerContext context, object controller)
        {
            ReleaseController(controller);
        }

        public void ReleaseController(object controller)
        {
            (controller as IDisposable)?.Dispose();
        }
    }
}
