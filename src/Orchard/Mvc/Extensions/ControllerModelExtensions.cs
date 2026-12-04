using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Orchard
{
    /// <summary>
    /// Synchronous model update helpers for controllers, used by the content drivers through <see cref="ContentManagement.IUpdateModel"/>.
    /// </summary>
    public static class ControllerModelExtensions
    {
        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model) where TModel : class
        {
            return controller.TryUpdateModel(model, null, null, null);
        }

        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix) where TModel : class
        {
            return controller.TryUpdateModel(model, prefix, null, null);
        }

        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, string[] includeProperties) where TModel : class
        {
            return controller.TryUpdateModel(model, null, includeProperties, null);
        }

        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix, string[] includeProperties) where TModel : class
        {
            return controller.TryUpdateModel(model, prefix, includeProperties, null);
        }

        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, IValueProvider valueProvider) where TModel : class
        {
            return controller.TryUpdateModel(model, null, null, null, valueProvider);
        }

        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix, IValueProvider valueProvider) where TModel : class
        {
            return controller.TryUpdateModel(model, prefix, null, null, valueProvider);
        }

        /// <summary>
        /// Updates the model from the values of the request (form, route values and query string) and validates it.
        /// </summary>
        public static bool TryUpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix, string[] includeProperties, string[] excludeProperties, IValueProvider valueProvider = null) where TModel : class
        {
            if (controller == null)
                throw new ArgumentNullException(nameof(controller));
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            Func<ModelMetadata, bool> propertyFilter = metadata =>
                (includeProperties == null || includeProperties.Length == 0 || includeProperties.Contains(metadata.PropertyName, StringComparer.OrdinalIgnoreCase))
                && (excludeProperties == null || !excludeProperties.Contains(metadata.PropertyName, StringComparer.OrdinalIgnoreCase));

            return controller
                .TryUpdateModelAsync(model, model.GetType(), prefix ?? string.Empty, valueProvider ?? controller.GetValueProvider(), propertyFilter)
                .GetAwaiter()
                .GetResult();
        }

        public static void UpdateModel<TModel>(this ControllerBase controller, TModel model) where TModel : class
        {
            controller.UpdateModel(model, null, null, null);
        }

        public static void UpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix) where TModel : class
        {
            controller.UpdateModel(model, prefix, null, null);
        }

        public static void UpdateModel<TModel>(this ControllerBase controller, TModel model, string prefix, string[] includeProperties, string[] excludeProperties) where TModel : class
        {
            if (!controller.TryUpdateModel(model, prefix, includeProperties, excludeProperties))
            {
                throw new InvalidOperationException("The model of type '" + typeof(TModel).FullName + "' could not be updated.");
            }
        }

        /// <summary>
        /// Generates the anti-forgery hidden field for a form built by a controller (outside of a view).
        /// </summary>
        public static Microsoft.AspNetCore.Html.IHtmlContent AntiForgeryToken(this ControllerBase controller)
        {
            var viewContext = Orchard.Mvc.ViewContextFactory.Create(controller.ControllerContext);
            return Orchard.Mvc.ViewContextFactory.CreateHtmlHelper(viewContext).AntiForgeryToken();
        }

        /// <summary>
        /// The value provider of the request (form, route values and query string).
        /// </summary>
        public static IValueProvider GetValueProvider(this ControllerBase controller)
        {
            return CompositeValueProvider.CreateAsync(controller.ControllerContext).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Converts the value provided to a type, like ValueProviderResult.ConvertTo did with ASP.NET MVC.
        /// </summary>
        public static object ConvertTo(this ValueProviderResult result, Type type)
        {
            if (result == ValueProviderResult.None)
                return null;

            if (type.IsArray)
            {
                var elementType = type.GetElementType();
                var values = result.Values.Select(v => ConvertValue(v, elementType, result.Culture)).ToArray();
                var array = Array.CreateInstance(elementType, values.Length);
                Array.Copy(values, array, values.Length);
                return array;
            }

            return ConvertValue(result.FirstValue, type, result.Culture);
        }

        /// <summary>
        /// The raw value provided (the values separated by commas), like ValueProviderResult.AttemptedValue() did with ASP.NET MVC.
        /// </summary>
        public static string AttemptedValue(this ValueProviderResult result)
        {
            return result == ValueProviderResult.None ? null : result.Values.ToString();
        }

        private static object ConvertValue(string value, Type type, CultureInfo culture)
        {
            if (value == null)
                return null;

            var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
            if (underlyingType == typeof(string))
                return value;

            if (string.IsNullOrEmpty(value))
                return null;

            return TypeDescriptor.GetConverter(underlyingType).ConvertFromString(null, culture ?? CultureInfo.InvariantCulture, value);
        }

        /// <summary>
        /// Encodes a value for an HTML attribute.
        /// </summary>
        public static string AttributeEncode(this IHtmlHelper htmlHelper, string value)
        {
            return value == null ? null : HtmlEncoder.Default.Encode(value);
        }

        public static string AttributeEncode(this IHtmlHelper htmlHelper, object value)
        {
            return htmlHelper.AttributeEncode(Convert.ToString(value, CultureInfo.CurrentCulture));
        }

        /// <summary>
        /// True when the application runs in the Development environment (the equivalent of compilation debug="true").
        /// </summary>
        public static bool IsDebuggingEnabled(this HttpContext httpContext)
        {
            var environment = httpContext?.RequestServices?.GetService<IWebHostEnvironment>();
            return environment != null && environment.IsDevelopment();
        }
    }
}
