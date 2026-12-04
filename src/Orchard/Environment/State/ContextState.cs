using System;
using System.Collections.Concurrent;
using System.Threading;
using Microsoft.AspNetCore.Http;
using Orchard.Mvc.Extensions;

namespace Orchard.Environment.State
{
    /// <summary>
    /// Holds some state for the current HttpContext or Logical Context
    /// </summary>
    /// <typeparam name="T">The type of data to store</typeparam>
    public class ContextState<T> where T : class
    {
        // Logical (async flowing) storage for background contexts, replacing CallContext.LogicalSetData.
        private static readonly ConcurrentDictionary<string, AsyncLocal<T>> _logicalData = new ConcurrentDictionary<string, AsyncLocal<T>>();
        private static readonly Microsoft.AspNetCore.Http.HttpContextAccessor _httpContextAccessor = new Microsoft.AspNetCore.Http.HttpContextAccessor();

        private readonly string _name;
        private readonly Func<T> _defaultValue;

        public ContextState(string name)
        {
            _name = name;
        }

        public ContextState(string name, Func<T> defaultValue)
        {
            _name = name;
            _defaultValue = defaultValue;
        }

        public T GetState()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext.IsBackgroundHttpContext())
            {
                var logicalData = _logicalData.GetOrAdd(_name, key => new AsyncLocal<T>());
                var data = logicalData.Value;

                if (data == null && _defaultValue != null)
                {
                    logicalData.Value = data = _defaultValue();
                }

                return data;
            }

            if (!httpContext.Items.TryGetValue(_name, out var value) || value == null)
            {
                httpContext.Items[_name] = value = _defaultValue == null ? null : _defaultValue();
            }

            return value as T;
        }

        public void SetState(T state)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext.IsBackgroundHttpContext())
            {
                _logicalData.GetOrAdd(_name, key => new AsyncLocal<T>()).Value = state;
            }
            else
            {
                httpContext.Items[_name] = state;
            }
        }
    }
}
