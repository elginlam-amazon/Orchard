using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Orchard
{
    /// <summary>
    /// Access to the controller and action information of an action descriptor.
    /// </summary>
    public static class ActionDescriptorExtensions
    {
        public static string GetControllerName(this ActionDescriptor descriptor)
        {
            if (descriptor is ControllerActionDescriptor controllerActionDescriptor)
                return controllerActionDescriptor.ControllerName;

            return descriptor.RouteValues.TryGetValue("controller", out var controller) ? controller : null;
        }

        public static string GetActionName(this ActionDescriptor descriptor)
        {
            if (descriptor is ControllerActionDescriptor controllerActionDescriptor)
                return controllerActionDescriptor.GetActionName();

            return descriptor.RouteValues.TryGetValue("action", out var action) ? action : null;
        }

        public static Type GetControllerType(this ActionDescriptor descriptor)
        {
            return (descriptor as ControllerActionDescriptor)?.ControllerTypeInfo?.AsType();
        }

        /// <summary>
        /// Returns the custom attributes declared on the action method.
        /// </summary>
        public static object[] GetCustomAttributes(this ActionDescriptor descriptor, Type attributeType, bool inherit)
        {
            var methodInfo = (descriptor as ControllerActionDescriptor)?.MethodInfo;
            return methodInfo != null ? methodInfo.GetCustomAttributes(attributeType, inherit) : Array.Empty<object>();
        }

        /// <summary>
        /// Returns the custom attributes declared on the controller of the action.
        /// </summary>
        public static object[] GetControllerCustomAttributes(this ActionDescriptor descriptor, Type attributeType, bool inherit)
        {
            var controllerType = (descriptor as ControllerActionDescriptor)?.ControllerTypeInfo;
            return controllerType != null ? controllerType.GetCustomAttributes(attributeType, inherit) : Array.Empty<object>();
        }

        public static bool IsDefined(this ActionDescriptor descriptor, Type attributeType, bool inherit)
        {
            return descriptor.GetCustomAttributes(attributeType, inherit).Any();
        }
    }
}
