using System;
using System.Collections.Generic;
using System.Linq;
using Autofac.Features.OwnedInstances;
using Microsoft.AspNetCore.Builder;
using Orchard.Environment.Configuration;
using Orchard.Exceptions;
using Orchard.Logging;
using Orchard.Mvc.ModelBinders;
using Orchard.Mvc.Routes;
using Orchard.Owin;
using Orchard.Tasks;
using Orchard.UI;
using Orchard.WebApi.Routes;
using IModelBinderProvider = Orchard.Mvc.ModelBinders.IModelBinderProvider;

namespace Orchard.Environment
{
    public class DefaultOrchardShell : IOrchardShell
    {
        private readonly IWorkContextAccessor _workContextAccessor;
        private readonly IEnumerable<IRouteProvider> _routeProviders;
        private readonly IEnumerable<IHttpRouteProvider> _httpRouteProviders;
        private readonly IRoutePublisher _routePublisher;
        private readonly IEnumerable<IModelBinderProvider> _modelBinderProviders;
        private readonly IModelBinderPublisher _modelBinderPublisher;
        private readonly IEnumerable<IOwinMiddlewareProvider> _owinMiddlewareProviders;
        private readonly ShellSettings _shellSettings;
        private readonly IServiceProvider _applicationServices;

        public DefaultOrchardShell(
            IWorkContextAccessor workContextAccessor,
            IEnumerable<IRouteProvider> routeProviders,
            IEnumerable<IHttpRouteProvider> httpRouteProviders,
            IRoutePublisher routePublisher,
            IEnumerable<IModelBinderProvider> modelBinderProviders,
            IModelBinderPublisher modelBinderPublisher,
            ISweepGenerator sweepGenerator,
            IEnumerable<IOwinMiddlewareProvider> owinMiddlewareProviders,
            ShellSettings shellSettings,
            IServiceProvider applicationServices = null)
        {
            _workContextAccessor = workContextAccessor;
            _routeProviders = routeProviders;
            _httpRouteProviders = httpRouteProviders;
            _routePublisher = routePublisher;
            _modelBinderProviders = modelBinderProviders;
            _modelBinderPublisher = modelBinderPublisher;
            Sweep = sweepGenerator;
            _owinMiddlewareProviders = owinMiddlewareProviders;
            _shellSettings = shellSettings;
            _applicationServices = applicationServices;

            Logger = NullLogger.Instance;
        }

        public ILogger Logger { get; set; }
        public ISweepGenerator Sweep { get; }

        public void Activate()
        {
            var appBuilder = new ApplicationBuilder(_applicationServices ?? EmptyServiceProvider.Instance);
            appBuilder.Properties["host.AppName"] = _shellSettings.Name;

            using (var scope = _workContextAccessor.CreateWorkContextScope())
            {
                var orderedMiddlewares = _owinMiddlewareProviders
                    .SelectMany(p => p.GetOwinMiddlewares())
                    .OrderBy(obj => obj.Priority, new FlatPositionComparer());

                foreach (var middleware in orderedMiddlewares)
                {
                    middleware.Configure(appBuilder);
                }

                // Register the Orchard middleware after all others.
                appBuilder.UseOrchard();

                var pipeline = appBuilder.Build();
                var allRoutes = new List<RouteDescriptor>();
                foreach (var routeProvider in _routeProviders)
                {
                    routeProvider.GetRoutes(allRoutes);
                }
                foreach (var routeProvider in _httpRouteProviders)
                {
                    routeProvider.GetRoutes(allRoutes);
                }

                _routePublisher.Publish(allRoutes, pipeline);
                _modelBinderPublisher.Publish(_modelBinderProviders.SelectMany(provider => provider.GetModelBinders()));

                using (var events = scope.Resolve<Owned<IOrchardShellEvents>>())
                {
                    events.Value.Activated();
                }
            }

            Sweep.Activate();
        }

        public void Terminate()
        {
            SafelyTerminate(() =>
            {
                using (var scope = _workContextAccessor.CreateWorkContextScope())
                {
                    using (var events = scope.Resolve<Owned<IOrchardShellEvents>>())
                    {
                        SafelyTerminate(() => events.Value.Terminating());
                    }
                }
            });

            SafelyTerminate(() => Sweep.Terminate());
        }

        private class EmptyServiceProvider : IServiceProvider
        {
            public static readonly EmptyServiceProvider Instance = new EmptyServiceProvider();

            public object GetService(Type serviceType)
            {
                return null;
            }
        }

        private void SafelyTerminate(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                if (ex.IsFatal())
                {
                    throw;
                }

                Logger.Error(ex, "An unexpected error occurred while terminating the Shell");
            }
        }
    }
}
