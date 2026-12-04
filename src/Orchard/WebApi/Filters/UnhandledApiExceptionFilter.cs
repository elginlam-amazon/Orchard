using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Orchard.Logging;

namespace Orchard.WebApi.Filters
{
    /// <summary>
    /// Logs the exceptions thrown by API controllers (controllers deriving from <see cref="ControllerBase"/> without view support).
    /// </summary>
    public class UnhandledApiExceptionFilter : IExceptionFilter, IApiFilterProvider
    {
        public UnhandledApiExceptionFilter()
        {
            Logger = NullLogger.Instance;
        }

        public ILogger Logger { get; set; }

        public void OnException(ExceptionContext context)
        {
            var actionDescriptor = context.ActionDescriptor as ControllerActionDescriptor;
            if (actionDescriptor == null || typeof(Controller).IsAssignableFrom(actionDescriptor.ControllerTypeInfo))
                return;

            if (context.Exception is TaskCanceledException)
                Logger.Warning(context.Exception, "A pending API operation was canceled by the client.");
            else
                Logger.Error(context.Exception, "An unhandled exception was thrown in an API operation.");
        }
    }
}
