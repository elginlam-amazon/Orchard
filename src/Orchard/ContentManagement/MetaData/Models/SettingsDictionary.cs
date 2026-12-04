using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Orchard.ContentManagement.MetaData.Models
{
    public class SettingsDictionary : Dictionary<string, string>
    {
        public SettingsDictionary() { }
        public SettingsDictionary(IDictionary<string, string> dictionary) : base(dictionary) { }

        /// <summary>
        /// Binds a model from the settings prefixed with the key (e.g. "TypeName.PropertyName").
        /// Returns null when no setting uses the prefix.
        /// </summary>
        public T TryGetModel<T>(string key) where T : class
        {
            return (T)BindModel(typeof(T), key);
        }

        private object BindModel(Type modelType, string prefix)
        {
            if (!ContainsPrefix(prefix))
                return null;

            if (IsSimpleType(modelType))
            {
                string value;
                return TryGetValue(prefix, out value) ? ConvertValue(value, modelType) : null;
            }

            if (modelType.IsAbstract || modelType.GetConstructor(Type.EmptyTypes) == null)
                return null;

            var model = Activator.CreateInstance(modelType);
            foreach (var property in modelType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!property.CanWrite || property.GetIndexParameters().Length > 0)
                    continue;

                var propertyKey = string.IsNullOrEmpty(prefix) ? property.Name : prefix + "." + property.Name;
                if (IsSimpleType(property.PropertyType))
                {
                    string value;
                    if (TryGetValue(propertyKey, out value))
                    {
                        try
                        {
                            property.SetValue(model, ConvertValue(value, property.PropertyType));
                        }
                        catch (Exception ex) when (ex is FormatException || ex is NotSupportedException || ex is ArgumentException || ex is OverflowException)
                        {
                            // invalid values are ignored, like model binding errors were
                        }
                    }
                }
                else if (ContainsPrefix(propertyKey))
                {
                    var value = BindModel(property.PropertyType, propertyKey);
                    if (value != null)
                        property.SetValue(model, value);
                }
            }

            return model;
        }

        private bool ContainsPrefix(string prefix)
        {
            if (string.IsNullOrEmpty(prefix))
                return Count > 0;

            return Keys.Any(k => k.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || k.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase)
                || k.StartsWith(prefix + "[", StringComparison.OrdinalIgnoreCase));
        }

        private new bool TryGetValue(string key, out string value)
        {
            var match = Keys.FirstOrDefault(k => k.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                value = null;
                return false;
            }

            value = this[match];
            return true;
        }

        private static bool IsSimpleType(Type type)
        {
            var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
            return underlyingType.IsPrimitive || underlyingType.IsEnum || underlyingType == typeof(string) || underlyingType == typeof(decimal)
                || underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset) || underlyingType == typeof(TimeSpan) || underlyingType == typeof(Guid);
        }

        private static object ConvertValue(string value, Type type)
        {
            var underlyingType = Nullable.GetUnderlyingType(type);
            if (string.IsNullOrEmpty(value))
            {
                return underlyingType != null || !type.IsValueType ? null : Activator.CreateInstance(type);
            }

            var targetType = underlyingType ?? type;

            // check boxes post "true,false"
            if (targetType == typeof(bool) && value.Contains(","))
            {
                value = value.Split(',')[0];
            }

            var converter = TypeDescriptor.GetConverter(targetType);
            return converter.ConvertFromString(null, CultureInfo.InvariantCulture, value);
        }

        public T TryGetModel<T>() where T : class
        {
            return TryGetModel<T>(typeof(T).Name);
        }

        public T GetModel<T>() where T : class, new()
        {
            return GetModel<T>(typeof(T).Name);
        }

        public T GetModel<T>(string key) where T : class, new()
        {
            return TryGetModel<T>(key) ?? new T();
        }
    }
}