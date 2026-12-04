using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;

namespace Orchard.Mvc
{
    /// <summary>
    /// Value provider reading values from a dictionary (port of the ASP.NET MVC 5 <c>DictionaryValueProvider&lt;TValue&gt;</c>).
    /// Supports prefix lookups ("Model" matches "Model.Property" and "Model[0]").
    /// </summary>
    public class DictionaryValueProvider<TValue> : IValueProvider
    {
        private readonly IDictionary<string, TValue> _values;
        private readonly CultureInfo _culture;
        private PrefixContainer _prefixContainer;

        public DictionaryValueProvider(IDictionary<string, TValue> dictionary, CultureInfo culture)
        {
            if (dictionary == null)
                throw new ArgumentNullException(nameof(dictionary));

            _values = new Dictionary<string, TValue>(dictionary, StringComparer.OrdinalIgnoreCase);
            _culture = culture;
        }

        private PrefixContainer PrefixContainer => _prefixContainer ??= new PrefixContainer(_values.Keys);

        public bool ContainsPrefix(string prefix)
        {
            return PrefixContainer.ContainsPrefix(prefix);
        }

        public ValueProviderResult GetValue(string key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));

            if (!_values.TryGetValue(key, out var value) || value == null)
                return ValueProviderResult.None;

            return new ValueProviderResult(ToStringValues(value), _culture);
        }

        private StringValues ToStringValues(object value)
        {
            switch (value)
            {
                case string text:
                    return new StringValues(text);
                case StringValues stringValues:
                    return stringValues;
                case string[] texts:
                    return new StringValues(texts);
                case IEnumerable enumerable:
                    var list = new List<string>();
                    foreach (var item in enumerable)
                    {
                        list.Add(Convert.ToString(item, _culture));
                    }
                    return new StringValues(list.ToArray());
                default:
                    return new StringValues(Convert.ToString(value, _culture));
            }
        }
    }
}
