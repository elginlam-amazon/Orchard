using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Filters;
using Orchard.WebApi.Filters;

namespace Orchard.Mvc.Filters
{
    /// <summary>
    /// Adds the filters registered in the current shell (<see cref="IFilterProvider"/> and <see cref="IApiFilterProvider"/>
    /// implementations) to the filter pipeline of every action.
    /// </summary>
    public class OrchardFilterProvider : Microsoft.AspNetCore.Mvc.Filters.IFilterProvider
    {
        // Runs after the default filter provider (order 0) so that the shell filters are appended to the attribute filters.
        public int Order => 100;

        public void OnProvidersExecuting(FilterProviderContext context)
        {
            var workContext = context.ActionContext.GetWorkContext();
            if (workContext == null)
                return;

            // Map IFilterProvider implementations to MVC filter items.
            // The shell filters run in registration order, before the filters declared with attributes
            // (as they did with the negative orders used with ASP.NET MVC 5).
            var filters = workContext.Resolve<IEnumerable<IFilterProvider>>().Cast<object>()
                .Concat(workContext.Resolve<IEnumerable<IApiFilterProvider>>())
                .OfType<IFilterMetadata>()
                .Distinct()
                .Select((filter, index) => new FilterItem(new FilterDescriptor(filter, FilterScope.Global) { Order = index - int.MaxValue / 2 }, filter) { IsReusable = false })
                .ToArray();

            for (var i = 0; i < filters.Length; i++)
            {
                context.Results.Insert(i, filters[i]);
            }
        }

        public void OnProvidersExecuted(FilterProviderContext context)
        {
        }
    }
}
