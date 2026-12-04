using System.Collections.Generic;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;

namespace Orchard
{
    public static class RequestCollectionExtensions
    {
        /// <summary>
        /// Copies the values of a query string, form or header collection to a dictionary, without replacing the existing entries.
        /// </summary>
        public static void CopyTo(this IEnumerable<KeyValuePair<string, StringValues>> collection, IDictionary<string, object> destination)
        {
            CopyTo(collection, destination, false);
        }

        public static void CopyTo(this IEnumerable<KeyValuePair<string, StringValues>> collection, IDictionary<string, object> destination, bool replaceEntries)
        {
            foreach (var entry in collection)
            {
                if (replaceEntries || !destination.ContainsKey(entry.Key))
                {
                    destination[entry.Key] = entry.Value.ToString();
                }
            }
        }

        /// <summary>
        /// Returns the comma-separated values of a form field, or <c>null</c> when the field is absent
        /// (same behavior as <c>NameValueCollection.Get(string)</c>).
        /// </summary>
        public static string Get(this IFormCollection collection, string key)
        {
            if (!collection.TryGetValue(key, out var values) || values.Count == 0)
                return null;

            return values.ToString();
        }

        /// <summary>
        /// Creates a value provider reading the fields of a posted form.
        /// </summary>
        public static IValueProvider ToValueProvider(this IFormCollection collection)
        {
            return new FormValueProvider(BindingSource.Form, collection, CultureInfo.CurrentCulture);
        }
    }
}
